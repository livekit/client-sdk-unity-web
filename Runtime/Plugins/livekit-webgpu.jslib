var WebGPULib = {
    $LKWebGPU__deps: ['$LKBridge'],
    $LKWebGPU: {
        Videos: {},
        VideoIndex: 1,
        FrameCopy: { Failed: -1, None: 0, ToPixels: 1, ToTexture: 2 },
    },

    AttachPolledVideo: function (videoPtr) {
        var id = LKWebGPU.VideoIndex++;
        LKWebGPU.Videos[id] = {
            element: LKBridge.PrepareVideo(videoPtr),
            lastTime: -1,
            texture: null,
            stagingTexture: null,
            gpuFailed: false,
            canvas: null,
            context: null,
        };
        return id;
    },

    DetachPolledVideo: function (id) {
        var video = LKWebGPU.Videos[id];
        if (video === undefined)
            return;

        if (video.stagingTexture !== null)
            video.stagingTexture.destroy();

        video.element.remove();
        delete LKWebGPU.Videos[id];
    },

    BindPolledVideoTexture: function (id, nativePtr) {
        var video = LKWebGPU.Videos[id];
        if (video === undefined)
            return false;

        video.lastTime = -1;
        video.texture = null;
        if (video.stagingTexture !== null) {
            video.stagingTexture.destroy();
            video.stagingTexture = null;
        }

        if (video.gpuFailed || typeof wgpu === 'undefined' || typeof GPUTexture === 'undefined' || !Module["WebGPU"] || !Module["WebGPU"].device)
            return false;

        var texture = wgpu[nativePtr];
        if (!(texture instanceof GPUTexture) || (texture.usage & GPUTextureUsage.COPY_DST) === 0)
            return false;

        video.stagingTexture = Module["WebGPU"].device.createTexture({
            size: [texture.width, texture.height],
            format: texture.format,
            usage: GPUTextureUsage.COPY_SRC | GPUTextureUsage.COPY_DST | GPUTextureUsage.RENDER_ATTACHMENT,
        });
        video.texture = texture;
        return true;
    },

    CopyVideoFrame: function (id, pixels, width, height) {
        var video = LKWebGPU.Videos[id];
        if (video === undefined)
            return LKWebGPU.FrameCopy.None;

        var element = video.element;
        var time = element.currentTime;
        if (element.paused || element.srcObject === null || element.readyState < 2 || time === video.lastTime)
            return LKWebGPU.FrameCopy.None;

        if (element.videoWidth !== width || element.videoHeight !== height)
            return LKWebGPU.FrameCopy.None;

        if (video.canvas === null) {
            video.canvas = document.createElement("canvas");
            video.context = video.canvas.getContext("2d", { willReadFrequently: video.texture === null });
        }

        if (video.canvas.width !== width || video.canvas.height !== height) {
            video.canvas.width = width;
            video.canvas.height = height;
        }

        video.context.setTransform(1, 0, 0, -1, 0, height);
        video.context.drawImage(element, 0, 0, width, height);

        if (video.texture !== null) {
            try {
                var device = Module["WebGPU"].device;
                device.queue.copyExternalImageToTexture(
                    { source: video.canvas }, { texture: video.stagingTexture }, [width, height]);

                var encoder = device.createCommandEncoder();
                encoder.copyTextureToTexture(
                    { texture: video.stagingTexture }, { texture: video.texture }, [width, height]);
                device.queue.submit([encoder.finish()]);
            } catch (e) {
                console.warn("Failed to copy a video frame on the GPU, falling back to the CPU", e);
                video.gpuFailed = true;
                video.canvas = null;
                return LKWebGPU.FrameCopy.Failed;
            }
            video.lastTime = time;
            return LKWebGPU.FrameCopy.ToTexture;
        }

        HEAPU8.set(video.context.getImageData(0, 0, width, height).data, pixels);
        video.lastTime = time;
        return LKWebGPU.FrameCopy.ToPixels;
    },
};

autoAddDeps(WebGPULib, '$LKWebGPU');
mergeInto(LibraryManager.library, WebGPULib);
