using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LiveKit
{
    internal sealed class WebGPUVideoSink : IVideoSink
    {
        private readonly int m_VideoId;
        private readonly Action<Texture2D> m_Received;
        private readonly Texture2D m_Texture;
        private readonly VideoPolling m_Polling;
        private byte[] m_Pixels = Array.Empty<byte>();
        private bool m_Announced;

        internal WebGPUVideoSink(JSHandle video, Action<Texture2D> received)
        {
            m_VideoId = JSNative.AttachPolledVideo(video);
            m_Received = received;
            m_Texture = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
            m_Polling = new GameObject("LiveKitVideo") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<VideoPolling>();
            m_Polling.Poll(this);
        }

        public Texture2D Texture()
        {
            return m_Texture;
        }

        public void Fit(int width, int height)
        {
            m_Texture.Reinitialize(width, height);
            m_Texture.Apply(false);

            var onGPU = JSNative.BindPolledVideoTexture(m_VideoId, m_Texture.GetNativeTexturePtr());
            m_Pixels = onGPU ? Array.Empty<byte>() : new byte[width * height * 4];
            m_Announced = false;
            Log.Debug($"WebGPUVideoSink: {width}x{height} frames are copied {(onGPU ? "on the GPU" : "through the CPU")}");
        }

        public void Dispose()
        {
            m_Polling.enabled = false;
            Object.Destroy(m_Polling.gameObject);
            Object.Destroy(m_Texture);
            JSNative.DetachPolledVideo(m_VideoId);
        }

        internal void Poll()
        {
            var copied = JSNative.CopyVideoFrame(m_VideoId, m_Pixels, m_Texture.width, m_Texture.height);
            if (copied == FrameCopy.None)
                return;

            if (copied == FrameCopy.Failed)
            {
                Fit(m_Texture.width, m_Texture.height);
                return;
            }

            if (copied == FrameCopy.ToPixels)
            {
                m_Texture.LoadRawTextureData(m_Pixels);
                m_Texture.Apply(false);
            }

            if (m_Announced)
                return;

            m_Announced = true;
            m_Received(m_Texture);
        }
    }
}
