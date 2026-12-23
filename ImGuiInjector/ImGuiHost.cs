extern alias nv;

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using BepInEx;
using ImGuiNET;
using UnityEngine;
using UnityEngine.Rendering;
using NVec2 = nv::System.Numerics.Vector2;

namespace ImGuiInjector;

public class ImGuiHost : MonoBehaviour
{
    private const int MouseButtons = 3;

    private readonly List<Mesh> _meshes = [];
    private readonly KeyboardInput _keyboard = new();
    private Texture2D _fontTex;
    private Material _mat;
    private CommandBuffer _cb;
    private Vector3[] _vertices = [];
    private Vector2[] _uvs = [];
    private Color32[] _colors = [];
    private int[] _triangles = [];
    private bool _frameReady;

    void Awake()
    {
        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.ConfigErrorRecoveryEnableAssert = false;
        io.Fonts.AddFontDefault();
        io.Fonts.GetTexDataAsRGBA32(out IntPtr px, out int w, out int h, out int bpp);

        var data = new byte[w * h * 4];
        Marshal.Copy(px, data, 0, data.Length);
        _fontTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        _fontTex.LoadRawTextureData(data);
        _fontTex.Apply();

        io.Fonts.SetTexID((IntPtr)1);
        io.Fonts.ClearTexData();

        _mat = new Material(Shader.Find("GUI/Text Shader")) { mainTexture = _fontTex };
        _cb = new CommandBuffer { name = "ImGui" };
    }

    void OnEnable() => RenderPipelineManager.endCameraRendering += OnEndCamera;

    void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnEndCamera;
        _keyboard.Dispose();
    }

    void Update()
    {
        if (UnityInput.Current.GetKeyDown(KeyCode.F1))
            ImGuiAPI.Visible = !ImGuiAPI.Visible;

        if (!ImGuiAPI.Visible)
        {
            Hide();
            return;
        }

        var io = ImGui.GetIO();
        io.DisplaySize = new NVec2(Screen.width, Screen.height);
        io.DeltaTime = Mathf.Max(Time.unscaledDeltaTime, 1e-5f);
        FeedMouse(io);
        _keyboard.Update();

        ImGui.NewFrame();
        ImGuiAPI.DrawAll();
        ImGui.Render();

        _frameReady = true;
    }

    private void Hide()
    {
        if (!_frameReady)
            return;

        _frameReady = false;
        _keyboard.Dispose();

        var io = ImGui.GetIO();
        io.ClearEventsQueue();
        io.ClearInputKeys();
        io.ClearInputMouse();
    }

    private static void FeedMouse(ImGuiIOPtr io)
    {
        var input = UnityInput.Current;
        io.AddMousePosEvent(input.mousePosition.x, Screen.height - input.mousePosition.y);

        for (var button = 0; button < MouseButtons; button++)
            io.AddMouseButtonEvent(button, input.GetMouseButton(button));

        var scroll = input.mouseScrollDelta;
        io.AddMouseWheelEvent(scroll.x, scroll.y);
    }

    static Camera GetFinalCamera()
    {
        Camera best = null;
        foreach (var c in Camera.allCameras)
        {
            if (c.cameraType != CameraType.Game || c.targetTexture != null) continue;
            if (best == null || c.depth >= best.depth) best = c;
        }
        return best;
    }

    void OnEndCamera(ScriptableRenderContext ctx, Camera cam)
    {
        if (!ImGuiAPI.Visible || !_frameReady) return;
        if (cam != GetFinalCamera()) return;

        var dd = ImGui.GetDrawData();
        float w = dd.DisplaySize.X, h = dd.DisplaySize.Y;

        _cb.Clear();
        _cb.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        _cb.SetViewport(new Rect(0, 0, w, h));
        var proj = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(0, w, h, 0, -1, 1), false);
        _cb.SetViewProjectionMatrices(Matrix4x4.identity, proj);

        for (var n = 0; n < dd.CmdListsCount; n++)
        {
            if (_meshes.Count <= n)
                _meshes.Add(new Mesh { indexFormat = IndexFormat.UInt32 });

            Draw(dd.CmdLists[n], _meshes[n], h);
        }

        _cb.DisableScissorRect();

        ctx.ExecuteCommandBuffer(_cb);
        ctx.Submit();
    }

    private void Draw(ImDrawListPtr list, Mesh mesh, float height)
    {
        FillVertices(list, mesh);
        mesh.subMeshCount = list.CmdBuffer.Size;

        for (var i = 0; i < list.CmdBuffer.Size; i++)
        {
            var cmd = list.CmdBuffer[i];
            var count = (int)cmd.ElemCount;
            Grow(ref _triangles, count);

            for (var k = 0; k < count; k++)
                _triangles[k] = list.IdxBuffer[(int)cmd.IdxOffset + k];

            mesh.SetTriangles(_triangles, 0, count, i, false, (int)cmd.VtxOffset);

            var r = cmd.ClipRect;
            _cb.EnableScissorRect(new Rect(r.X, height - r.W, r.Z - r.X, r.W - r.Y));
            _cb.DrawMesh(mesh, Matrix4x4.identity, _mat, i);
        }
    }

    private void FillVertices(ImDrawListPtr list, Mesh mesh)
    {
        var count = list.VtxBuffer.Size;
        Grow(ref _vertices, count);
        Grow(ref _uvs, count);
        Grow(ref _colors, count);

        for (var i = 0; i < count; i++)
        {
            var v = list.VtxBuffer[i];
            _vertices[i] = new Vector3(v.pos.X, v.pos.Y, 0);
            _uvs[i] = new Vector2(v.uv.X, v.uv.Y);
            uint c = v.col;
            _colors[i] = new Color32((byte)c, (byte)(c >> 8), (byte)(c >> 16), (byte)(c >> 24));
        }

        mesh.Clear();
        mesh.SetVertices(_vertices, 0, count);
        mesh.SetUVs(0, _uvs, 0, count);
        mesh.SetColors(_colors, 0, count);
    }

    private static void Grow<T>(ref T[] buffer, int count)
    {
        if (buffer.Length < count)
            buffer = new T[Mathf.NextPowerOfTwo(count)];
    }
}
