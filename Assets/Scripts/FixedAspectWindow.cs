using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
public sealed class FixedAspectWindow : MonoBehaviour
{
    private const float AspectRatio = 9f / 16f;
    private const int MinWidth = 360;
    private const int MinHeight = 640;

    private const int GWL_WNDPROC = -4;
    private const int WM_SIZING = 0x0214;
    private const int WM_GETMINMAXINFO = 0x0024;

    private const int WMSZ_LEFT = 1;
    private const int WMSZ_RIGHT = 2;
    private const int WMSZ_TOP = 3;
    private const int WMSZ_TOPLEFT = 4;
    private const int WMSZ_TOPRIGHT = 5;
    private const int WMSZ_BOTTOM = 6;
    private const int WMSZ_BOTTOMLEFT = 7;
    private const int WMSZ_BOTTOMRIGHT = 8;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT reserved;
        public POINT maxSize;
        public POINT maxPosition;
        public POINT minTrackSize;
        public POINT maxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    private delegate IntPtr WndProc(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);

    private IntPtr windowHandle;
    private IntPtr originalWndProc;
    private WndProc windowProc;

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int index, IntPtr value);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern IntPtr SetWindowLongPtr32(IntPtr hWnd, int index, IntPtr value);

    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProc(IntPtr previousWndProc, IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value)
    {
        return IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, index, value)
            : SetWindowLongPtr32(hWnd, index, value);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateInstance()
    {
        var host = new GameObject(nameof(FixedAspectWindow));
        DontDestroyOnLoad(host);
        host.AddComponent<FixedAspectWindow>();
    }

    private IEnumerator Start()
    {
        Screen.SetResolution(720, 1280, FullScreenMode.Windowed);
        yield return null;
        yield return null;

        windowHandle = GetActiveWindow();
        if (windowHandle == IntPtr.Zero)
            yield break;

        windowProc = WindowProcedure;
        originalWndProc = SetWindowLongPtr(
            windowHandle,
            GWL_WNDPROC,
            Marshal.GetFunctionPointerForDelegate(windowProc));

        if (originalWndProc == IntPtr.Zero)
            Debug.LogWarning("FixedAspectWindow could not install the Windows resize hook.");
    }

    private IntPtr WindowProcedure(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == WM_GETMINMAXINFO)
        {
            var info = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            info.minTrackSize.x = MinWidth;
            info.minTrackSize.y = MinHeight;
            Marshal.StructureToPtr(info, lParam, false);
        }
        else if (message == WM_SIZING)
        {
            var rect = Marshal.PtrToStructure<RECT>(lParam);
            ApplyAspectRatio(ref rect, wParam.ToInt32());
            Marshal.StructureToPtr(rect, lParam, false);
        }

        return CallWindowProc(originalWndProc, hWnd, message, wParam, lParam);
    }

    private static void ApplyAspectRatio(ref RECT rect, int edge)
    {
        var width = Mathf.Max(MinWidth, rect.right - rect.left);
        var height = Mathf.Max(MinHeight, rect.bottom - rect.top);

        var horizontalEdge = edge == WMSZ_LEFT || edge == WMSZ_RIGHT;
        var verticalEdge = edge == WMSZ_TOP || edge == WMSZ_BOTTOM;

        if (horizontalEdge || (!verticalEdge && width / (float)height >= AspectRatio))
            height = Mathf.Max(MinHeight, Mathf.RoundToInt(width / AspectRatio));
        else
            width = Mathf.Max(MinWidth, Mathf.RoundToInt(height * AspectRatio));

        switch (edge)
        {
            case WMSZ_LEFT:
                rect.left = rect.right - width;
                rect.top = rect.bottom - height;
                break;
            case WMSZ_TOP:
                rect.top = rect.bottom - height;
                rect.right = rect.left + width;
                break;
            case WMSZ_TOPLEFT:
                rect.left = rect.right - width;
                rect.top = rect.bottom - height;
                break;
            case WMSZ_BOTTOMLEFT:
                rect.left = rect.right - width;
                rect.bottom = rect.top + height;
                break;
            default:
                rect.right = rect.left + width;
                rect.bottom = rect.top + height;
                break;
        }
    }

    private void OnDestroy()
    {
        if (windowHandle != IntPtr.Zero && originalWndProc != IntPtr.Zero)
            SetWindowLongPtr(windowHandle, GWL_WNDPROC, originalWndProc);
    }
}
#endif
