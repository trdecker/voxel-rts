using System;
using Silk.NET.Maths;
using Silk.NET.OpenGL;

namespace MyMinecraftClone;

// Minimal helper: compiles a vertex + fragment shader into one GL program
// and gives us a tidy way to push matrix uniforms to it.
public sealed class Shader : IDisposable
{
    private readonly GL _gl;
    private readonly uint _handle;

    public Shader(GL gl, string vertexSource, string fragmentSource)
    {
        _gl = gl;

        uint vert = Compile(ShaderType.VertexShader, vertexSource);
        uint frag = Compile(ShaderType.FragmentShader, fragmentSource);

        _handle = _gl.CreateProgram();
        _gl.AttachShader(_handle, vert);
        _gl.AttachShader(_handle, frag);
        _gl.LinkProgram(_handle);

        _gl.GetProgram(_handle, ProgramPropertyARB.LinkStatus, out int linked);
        if (linked == 0)
            throw new Exception($"Program link error: {_gl.GetProgramInfoLog(_handle)}");

        // The program now contains the compiled code; drop the intermediates.
        _gl.DetachShader(_handle, vert);
        _gl.DetachShader(_handle, frag);
        _gl.DeleteShader(vert);
        _gl.DeleteShader(frag);
    }

    public void Use() => _gl.UseProgram(_handle);

    public unsafe void SetMatrix(string name, Matrix4X4<float> value)
    {
        int location = _gl.GetUniformLocation(_handle, name);
        if (location == -1)
            throw new Exception($"Uniform '{name}' not found (it may have been optimised out).");

        // Silk.NET.Maths matrices are row-major; uploaded with transpose:false
        // they pair correctly with the (projection * view * model * vec) order
        // used in the vertex shader.
        _gl.UniformMatrix4(location, 1, false, (float*)&value);
    }

    private uint Compile(ShaderType type, string source)
    {
        uint shader = _gl.CreateShader(type);
        _gl.ShaderSource(shader, source);
        _gl.CompileShader(shader);

        _gl.GetShader(shader, ShaderParameterName.CompileStatus, out int compiled);
        if (compiled == 0)
            throw new Exception($"{type} compile error: {_gl.GetShaderInfoLog(shader)}");

        return shader;
    }

    public void Dispose() => _gl.DeleteProgram(_handle);
}