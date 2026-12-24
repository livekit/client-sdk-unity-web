using System;
using UnityEngine;

namespace LiveKit
{
    internal interface IVideoSink : IDisposable
    {
        Texture2D Texture();

        void Fit(int width, int height);
    }
}
