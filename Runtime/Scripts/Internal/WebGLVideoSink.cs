using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LiveKit
{
    internal sealed class WebGLVideoSink : IVideoSink
    {
        private readonly int m_TextureId;
        private readonly Action<Texture2D> m_Received;
        private Texture2D m_Texture;

        internal WebGLVideoSink(JSHandle video, Action<Texture2D> received)
        {
            m_TextureId = JSNative.NewTexture();
            m_Received = received;
            m_Texture = ExternalTexture(1, 1);
            JSNative.AttachVideo(video, m_TextureId);
        }

        public Texture2D Texture()
        {
            return m_Texture;
        }

        public void Fit(int width, int height)
        {
            Object.Destroy(m_Texture);
            m_Texture = ExternalTexture(width, height);
            m_Received(m_Texture);
        }

        public void Dispose()
        {
            Object.Destroy(m_Texture);
            JSNative.DestroyTexture(m_TextureId);
        }

        private Texture2D ExternalTexture(int width, int height)
        {
            return Texture2D.CreateExternalTexture(width, height, TextureFormat.RGBA32, false, true, (IntPtr)m_TextureId);
        }
    }
}
