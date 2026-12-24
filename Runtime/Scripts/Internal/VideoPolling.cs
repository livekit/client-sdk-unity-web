using System;
using UnityEngine;

namespace LiveKit
{
    internal sealed class VideoPolling : MonoBehaviour
    {
        private WeakReference<WebGPUVideoSink> m_Sink = new WeakReference<WebGPUVideoSink>(null);

        internal void Poll(WebGPUVideoSink sink)
        {
            m_Sink = new WeakReference<WebGPUVideoSink>(sink);
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (!m_Sink.TryGetTarget(out var sink))
                return;

            try
            {
                sink.Poll();
            }
            catch (Exception e)
            {
                Log.Error($"Error happened while polling a video frame, or on HTMLVideoElement.VideoReceived: {Environment.NewLine} {e.Message}");
            }
        }
    }
}
