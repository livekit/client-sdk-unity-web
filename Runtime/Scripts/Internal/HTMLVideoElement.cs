using System;
using AOT;
using UnityEngine;
using UnityEngine.Scripting;

namespace LiveKit
{
    public class HTMLVideoElement : HTMLMediaElement
    {
        public int VideoWidth
        {
            get
            {
                JSNative.PushString("videoWidth");
                return (int)JSNative.GetNumber(JSNative.GetProperty(NativeHandle));
            }
        }

        public int VideoHeight
        {
            get
            {
                JSNative.PushString("videoHeight");
                return (int)JSNative.GetNumber(JSNative.GetProperty(NativeHandle));
            }
        }

        [MonoPInvokeCallback(typeof(JSNative.JSDelegate))]
        private static void ResizeEvent(IntPtr ptr)
        {
            try
            {
                var handle = new JSHandle(ptr, true);
                if (!JSNative.IsObject(handle))
                    return;

                var el = Acquire<HTMLVideoElement>(handle);
                Log.Debug($"Received HTMLVideoElement.Resize {el.VideoWidth}x{el.VideoHeight}");

                if (el.VideoWidth == 0 || el.VideoHeight == 0)
                    Debug.LogError($"HTMLVideoElement.Resize - Wrong size: {el.VideoWidth}*{el.VideoHeight}");

                el.FitSink();
            }
            catch (Exception e)
            {
                Log.Error($"Error happened on HTMLVideoElement.VideoReceived ( Is your listeners working correctly ? ): {Environment.NewLine} {e.Message}");
            }
        }

        public delegate void VideoReceivedDelegate(Texture2D tex);
        public event VideoReceivedDelegate VideoReceived;

        public Texture2D Texture => m_Sink.Texture();
        private readonly IVideoSink m_Sink;

        [Preserve]
        internal HTMLVideoElement(JSHandle handle) : base(handle)
        {
            Action<Texture2D> received = tex => VideoReceived?.Invoke(tex);
            m_Sink = JSNative.GetGraphicsContext() == GraphicsContext.WebGPU
                ? (IVideoSink)new WebGPUVideoSink(NativeHandle, received)
                : new WebGLVideoSink(NativeHandle, received);

            FitSink();
            AddEventListener("resize", ResizeEvent);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            m_Sink.Dispose();
        }

        private void FitSink()
        {
            m_Sink.Fit(Math.Max(VideoWidth, 1), Math.Max(VideoHeight, 1));
        }
    }
};
