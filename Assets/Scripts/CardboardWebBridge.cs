using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class CardboardWebBridge : MonoBehaviour
{
    [Header("伺服器設定")]
    public int port = 8080;
    public int streamWidth = 640;
    public int streamHeight = 360;
    [Range(20, 90)] public int jpegQuality = 35;
    [Range(5, 30)] public float targetFps = 20f;

    [Header("頭部追蹤目標")]
    public Transform yawPivot;           // 拖 CameraYawPivot
    public Transform cameraPitchTarget;  // 拖 mainCamara
    public bool invertYaw = false;
    public bool invertPitch = false;

    [Header("狀態（只讀）")]
    public bool phoneConnected;

    HttpListener _listener;
    CancellationTokenSource _cts;
    readonly object _frameLock = new object();
    readonly object _gyroLock = new object();
    byte[] _latestJpeg;

    float _alpha, _beta, _gamma, _screenOrient = 90f;
    long _lastGyroTicks;
    bool _hasGyro, _needRecenter = true;
    Quaternion _yawOffset = Quaternion.identity;

    Texture2D _fullTex, _streamTex;
    RenderTexture _smallRT;
    int _lastW, _lastH;

    void Start()
    {
        Application.runInBackground = true;
        _streamTex = new Texture2D(streamWidth, streamHeight, TextureFormat.RGB24, false);
        _smallRT = new RenderTexture(streamWidth, streamHeight, 0);

        StartServer();
        //StartCoroutine(CaptureLoop());
    }

    void OnDestroy()
    {
        PlayerControllerAndStamina.ExternalHeadTracking = false;
        _cts?.Cancel();
        try { _listener?.Stop(); _listener?.Close(); } catch { }
        if (_fullTex != null) Destroy(_fullTex);
        if (_streamTex != null) Destroy(_streamTex);
        if (_smallRT != null) { _smallRT.Release(); Destroy(_smallRT); }
    }

    void LateUpdate()
    {
        bool connected = _hasGyro && ((DateTime.UtcNow.Ticks - Interlocked.Read(ref _lastGyroTicks)) < TimeSpan.TicksPerSecond * 3);
        phoneConnected = connected;
        PlayerControllerAndStamina.ExternalHeadTracking = connected;
        if (!connected) return;

        float a, b, g, o;
        bool recenter;
        lock (_gyroLock)
        {
            a = _alpha; b = _beta; g = _gamma; o = _screenOrient;
            recenter = _needRecenter;
            _needRecenter = false;
        }

        float sign = o < 0 ? -1f : 1f;
        float pitch = 90f + g * sign;
        if (invertPitch) pitch = -pitch;
        pitch = Mathf.Clamp(pitch, -80f, 80f);

        float yaw = invertYaw ? a : -a;
        if (recenter)
            _yawOffset = Quaternion.Euler(0f, -yaw, 0f);

        Quaternion targetYaw = _yawOffset * Quaternion.Euler(0f, yaw, 0f);

        if (yawPivot != null)
            yawPivot.localRotation = targetYaw;
        if (cameraPitchTarget != null)
            cameraPitchTarget.localEulerAngles = new Vector3(pitch, 0f, 0f);
    }

    IEnumerator CaptureLoop()
    {
        float interval = 1f / Mathf.Max(5f, targetFps);
        var eof = new WaitForEndOfFrame();

        while (true)
        {
            yield return eof;

            int w = Screen.width, h = Screen.height;
            if (_fullTex == null || _lastW != w || _lastH != h)
            {
                if (_fullTex != null) Destroy(_fullTex);
                _fullTex = new Texture2D(w, h, TextureFormat.RGB24, false);
                _lastW = w; _lastH = h;
            }

            _fullTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _fullTex.Apply(false);

            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(_fullTex, _smallRT);
            RenderTexture.active = _smallRT;
            _streamTex.ReadPixels(new Rect(0, 0, streamWidth, streamHeight), 0, 0);
            _streamTex.Apply(false);
            RenderTexture.active = prev;

            byte[] jpg = _streamTex.EncodeToJPG(jpegQuality);
            lock (_frameLock) _latestJpeg = jpg;

            yield return new WaitForSecondsRealtime(interval);
        }
    }

    void StartServer()
    {
        _cts = new CancellationTokenSource();
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://localhost:{port}/");
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _listener.Start();
        Debug.Log($"[CardboardVR] Server started on http://localhost:{port}/");
        Task.Run(() => AcceptLoop(_cts.Token));
    }

    async Task AcceptLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync(); }
            catch { break; }

            _ = Task.Run(() => HandleRequest(ctx, ct), ct);
        }
    }

    async Task HandleRequest(HttpListenerContext ctx, CancellationToken ct)
    {
        string path = ctx.Request.Url.AbsolutePath;

        if (path == "/gyro")
        {
            var q = ctx.Request.QueryString;
            if (q["recenter"] == "1")
            {
                lock (_gyroLock) _needRecenter = true;
            }
            else if (
                float.TryParse(q["a"], NumberStyles.Float, CultureInfo.InvariantCulture, out float a) &&
                float.TryParse(q["b"], NumberStyles.Float, CultureInfo.InvariantCulture, out float b) &&
                float.TryParse(q["g"], NumberStyles.Float, CultureInfo.InvariantCulture, out float g) &&
                float.TryParse(q["o"], NumberStyles.Float, CultureInfo.InvariantCulture, out float o))
            {
                lock (_gyroLock)
                {
                    _alpha = a; _beta = b; _gamma = g; _screenOrient = o;
                    _hasGyro = true;
                }
                Interlocked.Exchange(ref _lastGyroTicks, DateTime.UtcNow.Ticks);
            }
            ctx.Response.StatusCode = 204;
            ctx.Response.Close();
            return;
        }

        if (path == "/stream")
        {
            await HandleMjpegStream(ctx, ct);
            return;
        }

        byte[] html = Encoding.UTF8.GetBytes(HtmlPage);
        ctx.Response.ContentType = "text/html; charset=utf-8";
        ctx.Response.ContentLength64 = html.Length;
        await ctx.Response.OutputStream.WriteAsync(html, 0, html.Length, ct);
        ctx.Response.Close();
    }

    async Task HandleMjpegStream(HttpListenerContext ctx, CancellationToken ct)
    {
        ctx.Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
        ctx.Response.SendChunked = true;
        Stream os = ctx.Response.OutputStream;
        byte[] lastSent = null;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                byte[] jpg;
                lock (_frameLock) jpg = _latestJpeg;

                if (jpg != null && jpg != lastSent)
                {
                    lastSent = jpg;
                    string header = $"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {jpg.Length}\r\n\r\n";
                    byte[] hBytes = Encoding.ASCII.GetBytes(header);
                    await os.WriteAsync(hBytes, 0, hBytes.Length, ct);
                    await os.WriteAsync(jpg, 0, jpg.Length, ct);
                    byte[] end = Encoding.ASCII.GetBytes("\r\n");
                    await os.WriteAsync(end, 0, end.Length, ct);
                    await os.FlushAsync(ct);
                }
                await Task.Delay(33, ct);
            }
        }
        catch { }
        finally { try { ctx.Response.Close(); } catch { } }
    }

    const string HtmlPage = @"<!DOCTYPE html>
<html>
<head>
<meta charset='utf-8'>
<meta name='viewport' content='width=device-width,initial-scale=1,maximum-scale=1,user-scalable=no'>
<meta name='apple-mobile-web-app-capable' content='yes'>
<title>UnderTheSeal VR</title>
<style>
  html,body{margin:0;padding:0;background:#000;overflow:hidden;width:100%;height:100%;}
  #view{width:100vw;height:100vh;object-fit:contain;display:block;margin:auto;}
  #ui{position:fixed;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;background:rgba(0,0,0,0.85);color:#fff;font-family:-apple-system,sans-serif;gap:14px;}
  button{padding:14px 28px;font-size:18px;border:none;border-radius:10px;background:#0d9488;color:#fff;font-weight:bold;}
  #recenter{position:fixed;top:8px;left:50%;transform:translateX(-50%);padding:6px 14px;font-size:12px;opacity:0.55;display:none;}
  #dbg{position:fixed;bottom:4px;left:50%;transform:translateX(-50%);color:#0f0;font:11px monospace;background:rgba(0,0,0,.5);padding:2px 8px;display:none;}
</style>
</head>
<body>
<img id='view' src='/stream' alt='stream'>
<button id='recenter'>Recenter</button>
<div id='dbg'>waiting gyro...</div>
<div id='ui'>
  <h2>UnderTheSeal VR</h2>
  <p style='opacity:.8;font-size:14px'>橫放手機 → 點按鈕允許陀螺儀 → 放入 Cardboard</p>
  <button id='start'>開始 VR</button>
  <div id='status' style='font-size:12px;opacity:.7'></div>
</div>
<script>
const statusEl = document.getElementById('status');
const recenterBtn = document.getElementById('recenter');
const dbg = document.getElementById('dbg');
let lastSend = 0, busy = false;

recenterBtn.onclick = () => fetch('/gyro?recenter=1').catch(()=>{});

document.getElementById('start').onclick = async () => {
  try {
    if (typeof DeviceOrientationEvent !== 'undefined' && typeof DeviceOrientationEvent.requestPermission === 'function') {
      const perm = await DeviceOrientationEvent.requestPermission();
      if (perm !== 'granted') { statusEl.textContent = '未允許陀螺儀權限'; return; }
    }
    document.getElementById('ui').style.display = 'none';
    recenterBtn.style.display = 'block';
    dbg.style.display = 'block';
    document.getElementById('view').src = '/stream?t=' + Date.now();

    window.addEventListener('deviceorientation', (e) => {
      const a = (e.alpha ?? 0).toFixed(1);
      const b = (e.beta ?? 0).toFixed(1);
      const g = (e.gamma ?? 0).toFixed(1);
      const o = (screen.orientation ? screen.orientation.angle : (window.orientation || 90));
      dbg.textContent = `a:${a} b:${b} g:${g} o:${o}`;
      const now = performance.now();
      if (busy || now - lastSend < 60) return;
      lastSend = now; busy = true;
      fetch(`/gyro?a=${a}&b=${b}&g=${g}&o=${o}`, {keepalive:false})
        .catch(()=>{})
        .finally(()=>{ busy = false; });
    });
  } catch (err) {
    statusEl.textContent = err.message;
  }
};
</script>
</body>
</html>";
}