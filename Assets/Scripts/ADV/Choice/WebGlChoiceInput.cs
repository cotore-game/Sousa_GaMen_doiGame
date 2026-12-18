#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using ADV.Core;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace ADV.Presentation
{
    internal static class WebGlChoiceInput
    {
        [DllImport("__Internal")]
        private static extern void NovelChoice_Open(string placeholder, int characterLimit);

        [DllImport("__Internal")]
        private static extern void NovelChoice_Position(float left, float top, float width, float height);

        [DllImport("__Internal")]
        private static extern bool NovelChoice_ConsumeEdit();

        [DllImport("__Internal")]
        private static extern IntPtr NovelChoice_TakeAnswer();

        [DllImport("__Internal")]
        private static extern void NovelChoice_Free(IntPtr answer);

        [DllImport("__Internal")]
        private static extern void NovelChoice_Close();

        public static async UniTask<string> ReadAsync(
            TMP_InputField field, Action onEdit, CancellableTask cancellable)
        {
            var rect = (RectTransform)field.transform;
            var canvas = field.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            bool previousCapture = WebGLInput.captureAllKeyboardInput;
            WebGLInput.captureAllKeyboardInput = false;

            try
            {
                NovelChoice_Open((field.placeholder as TMP_Text)?.text ?? "", field.characterLimit);
                while (field != null && field.isActiveAndEnabled && !(cancellable?.IsCancellationRequested ?? false))
                {
                    rect.GetWorldCorners(corners);
                    Vector2 lowerLeft = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
                    Vector2 upperRight = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
                    NovelChoice_Position(
                        lowerLeft.x / Screen.width,
                        1f - upperRight.y / Screen.height,
                        (upperRight.x - lowerLeft.x) / Screen.width,
                        (upperRight.y - lowerLeft.y) / Screen.height);

                    if (NovelChoice_ConsumeEdit()) onEdit();
                    IntPtr answer = NovelChoice_TakeAnswer();
                    if (answer != IntPtr.Zero)
                    {
                        try { return Marshal.PtrToStringUTF8(answer); }
                        finally { NovelChoice_Free(answer); }
                    }
                    await UniTask.Yield();
                }
                return null;
            }
            finally
            {
                NovelChoice_Close();
                WebGLInput.captureAllKeyboardInput = previousCapture;
            }
        }
    }
}
#endif
