using System;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;

namespace MyMinecraftClone;

public static class Program
{
    private static IWindow _window = null!;
    private static GL _gl = null!;
    private static IInputContext _input = null!;
    private static IKeyboard _keyboard = null!;

    private static uint _vao;
    private static uint _vbo;
    private static Shader _shader = null!;
    private static Camera _camera = null!;

    private static Vector2D<float> _lastMousePos;
    private static bool _firstMouse = true;

    private const uint VertexCount = 36; // 6 faces * 2 triangles * 3 vertices

    public static void Main()
    {
        var options = WindowOptions.Default with
        {
            Size = new Vector2D<int>(1280, 720),
            Title = "My Minecraft Clone",
        };

        _window = Window.Create(options);

        _window.Load += OnLoad;
        _window.Update += OnUpdate;
        _window.Render += OnRender;
        _window.FramebufferResize += OnResize;
        _window.Closing += OnClosing;

        _window.Run();
        _window.Dispose();
    }

    private static unsafe void OnLoad()
    {
        _gl = GL.GetApi(_window);
        _gl.ClearColor(0.52f, 0.70f, 0.92f, 1.0f); // sky blue
        _gl.Enable(EnableCap.DepthTest);            // so near faces hide far ones

        // ---- Input ----
        _input = _window.CreateInput();
        _keyboard = _input.Keyboards[0];
        _keyboard.KeyDown += (_, key, _) =>
        {
            if (key == Key.Escape) _window.Close();
        };

        foreach (IMouse mouse in _input.Mice)
        {
            mouse.Cursor.CursorMode = CursorMode.Disabled; // lock + hide for FPS look
            mouse.MouseMove += OnMouseMove;
        }

        // ---- Upload the cube to the GPU ----
        _vao = _gl.GenVertexArray();
        _gl.BindVertexArray(_vao);

        _vbo = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);

        fixed (float* data = CubeVertices)
        {
            _gl.BufferData(
                BufferTargetARB.ArrayBuffer,
                (nuint)(CubeVertices.Length * sizeof(float)),
                data,
                BufferUsageARB.StaticDraw);
        }

        const uint stride = 6 * sizeof(float); // 3 position + 3 color per vertex

        // attribute 0 -> position
        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, (void*)0);
        _gl.EnableVertexAttribArray(0);

        // attribute 1 -> color
        _gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, (void*)(3 * sizeof(float)));
        _gl.EnableVertexAttribArray(1);

        _gl.BindVertexArray(0);

        _shader = new Shader(_gl, VertexShaderSource, FragmentShaderSource);
        _camera = new Camera(new Vector3D<float>(2.5f, 2.5f, 5f));
    }

    private static void OnUpdate(double deltaTime)
    {
        float velocity = _camera.MoveSpeed * (float)deltaTime;
        var worldUp = new Vector3D<float>(0f, 1f, 0f);

        if (_keyboard.IsKeyPressed(Key.W)) _camera.Position += _camera.Front * velocity;
        if (_keyboard.IsKeyPressed(Key.S)) _camera.Position -= _camera.Front * velocity;
        if (_keyboard.IsKeyPressed(Key.A)) _camera.Position -= _camera.Right * velocity;
        if (_keyboard.IsKeyPressed(Key.D)) _camera.Position += _camera.Right * velocity;
        if (_keyboard.IsKeyPressed(Key.Space)) _camera.Position += worldUp * velocity;
        if (_keyboard.IsKeyPressed(Key.ShiftLeft)) _camera.Position -= worldUp * velocity;
    }

    private static void OnRender(double deltaTime)
    {
        _gl.Clear((uint)(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit));

        _shader.Use();

        float aspect = _window.Size.Y == 0
            ? 1f
            : (float)_window.Size.X / _window.Size.Y;

        _shader.SetMatrix("uModel", Matrix4X4<float>.Identity);
        _shader.SetMatrix("uView", _camera.GetViewMatrix());
        _shader.SetMatrix("uProjection", _camera.GetProjectionMatrix(aspect));

        _gl.BindVertexArray(_vao);
        _gl.DrawArrays(PrimitiveType.Triangles, 0, VertexCount);
        _gl.BindVertexArray(0);
    }

    private static void OnResize(Vector2D<int> newSize) => _gl.Viewport(newSize);

    private static void OnMouseMove(IMouse mouse, System.Numerics.Vector2 position)
    {
        if (_firstMouse)
        {
            _lastMousePos = new Vector2D<float>(position.X, position.Y);
            _firstMouse = false;
            return;
        }

        float deltaX = position.X - _lastMousePos.X;
        float deltaY = position.Y - _lastMousePos.Y;
        _lastMousePos = new Vector2D<float>(position.X, position.Y);

        _camera.Look(deltaX, deltaY);
    }

    private static void OnClosing()
    {
        _shader.Dispose();
        _gl.DeleteBuffer(_vbo);
        _gl.DeleteVertexArray(_vao);
        _input.Dispose();
    }

    // ----------------------------------------------------------------------
    // Shaders
    // ----------------------------------------------------------------------

    private const string VertexShaderSource = """
        #version 330 core
        layout (location = 0) in vec3 aPosition;
        layout (location = 1) in vec3 aColor;

        uniform mat4 uModel;
        uniform mat4 uView;
        uniform mat4 uProjection;

        out vec3 vColor;

        void main()
        {
            gl_Position = uProjection * uView * uModel * vec4(aPosition, 1.0);
            vColor = aColor;
        }
        """;

    private const string FragmentShaderSource = """
        #version 330 core
        in vec3 vColor;
        out vec4 FragColor;

        void main()
        {
            FragColor = vec4(vColor, 1.0);
        }
        """;

    // ----------------------------------------------------------------------
    // Cube geometry: 36 vertices, each = position(x,y,z) + color(r,g,b).
    // Each face gets a different brightness so the 3D form reads clearly,
    // mimicking Minecraft's directional face shading (top brightest, bottom
    // darkest). Back-face culling is left off, so winding order doesn't matter.
    // ----------------------------------------------------------------------
    private static readonly float[] CubeVertices =
    {
        // Front face (+Z)  color 0.36, 0.60, 0.28
        -0.5f, -0.5f,  0.5f,  0.36f, 0.60f, 0.28f,
         0.5f, -0.5f,  0.5f,  0.36f, 0.60f, 0.28f,
         0.5f,  0.5f,  0.5f,  0.36f, 0.60f, 0.28f,
        -0.5f, -0.5f,  0.5f,  0.36f, 0.60f, 0.28f,
         0.5f,  0.5f,  0.5f,  0.36f, 0.60f, 0.28f,
        -0.5f,  0.5f,  0.5f,  0.36f, 0.60f, 0.28f,

        // Back face (-Z)  color 0.36, 0.60, 0.28
         0.5f, -0.5f, -0.5f,  0.36f, 0.60f, 0.28f,
        -0.5f, -0.5f, -0.5f,  0.36f, 0.60f, 0.28f,
        -0.5f,  0.5f, -0.5f,  0.36f, 0.60f, 0.28f,
         0.5f, -0.5f, -0.5f,  0.36f, 0.60f, 0.28f,
        -0.5f,  0.5f, -0.5f,  0.36f, 0.60f, 0.28f,
         0.5f,  0.5f, -0.5f,  0.36f, 0.60f, 0.28f,

        // Left face (-X)  color 0.2925, 0.4875, 0.2275
        -0.5f, -0.5f, -0.5f,  0.2925f, 0.4875f, 0.2275f,
        -0.5f, -0.5f,  0.5f,  0.2925f, 0.4875f, 0.2275f,
        -0.5f,  0.5f,  0.5f,  0.2925f, 0.4875f, 0.2275f,
        -0.5f, -0.5f, -0.5f,  0.2925f, 0.4875f, 0.2275f,
        -0.5f,  0.5f,  0.5f,  0.2925f, 0.4875f, 0.2275f,
        -0.5f,  0.5f, -0.5f,  0.2925f, 0.4875f, 0.2275f,

        // Right face (+X)  color 0.2925, 0.4875, 0.2275
         0.5f, -0.5f,  0.5f,  0.2925f, 0.4875f, 0.2275f,
         0.5f, -0.5f, -0.5f,  0.2925f, 0.4875f, 0.2275f,
         0.5f,  0.5f, -0.5f,  0.2925f, 0.4875f, 0.2275f,
         0.5f, -0.5f,  0.5f,  0.2925f, 0.4875f, 0.2275f,
         0.5f,  0.5f, -0.5f,  0.2925f, 0.4875f, 0.2275f,
         0.5f,  0.5f,  0.5f,  0.2925f, 0.4875f, 0.2275f,

        // Top face (+Y)  color 0.45, 0.75, 0.35  (brightest)
        -0.5f,  0.5f,  0.5f,  0.45f, 0.75f, 0.35f,
         0.5f,  0.5f,  0.5f,  0.45f, 0.75f, 0.35f,
         0.5f,  0.5f, -0.5f,  0.45f, 0.75f, 0.35f,
        -0.5f,  0.5f,  0.5f,  0.45f, 0.75f, 0.35f,
         0.5f,  0.5f, -0.5f,  0.45f, 0.75f, 0.35f,
        -0.5f,  0.5f, -0.5f,  0.45f, 0.75f, 0.35f,

        // Bottom face (-Y)  color 0.2025, 0.3375, 0.1575  (darkest)
        -0.5f, -0.5f, -0.5f,  0.2025f, 0.3375f, 0.1575f,
         0.5f, -0.5f, -0.5f,  0.2025f, 0.3375f, 0.1575f,
         0.5f, -0.5f,  0.5f,  0.2025f, 0.3375f, 0.1575f,
        -0.5f, -0.5f, -0.5f,  0.2025f, 0.3375f, 0.1575f,
         0.5f, -0.5f,  0.5f,  0.2025f, 0.3375f, 0.1575f,
        -0.5f, -0.5f,  0.5f,  0.2025f, 0.3375f, 0.1575f,
    };
}