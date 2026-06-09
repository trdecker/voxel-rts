using System;
using Silk.NET.Maths;

namespace MyMinecraftClone;

// A basic free-fly ("noclip") camera. WASD moves, the mouse looks around,
// space/shift go up/down. This is your eyes in the world for now; later it
// becomes the player's head once you add a body and collision.
public sealed class Camera
{
    public Vector3D<float> Position;

    public Vector3D<float> Front { get; private set; } = new(0f, 0f, -1f);
    public Vector3D<float> Right { get; private set; } = new(1f, 0f, 0f);
    public Vector3D<float> Up { get; private set; } = new(0f, 1f, 0f);

    private static readonly Vector3D<float> WorldUp = new(0f, 1f, 0f);

    private float _yaw = -90f;   // -90 so we start looking down -Z
    private float _pitch = 0f;

    public float MoveSpeed = 6f;          // world units per second
    public float MouseSensitivity = 0.1f;
    public float FovDegrees = 45f;

    public Camera(Vector3D<float> startPosition)
    {
        Position = startPosition;
        UpdateVectors();
    }

    public Matrix4X4<float> GetViewMatrix()
        => Matrix4X4.CreateLookAt(Position, Position + Front, Up);

    public Matrix4X4<float> GetProjectionMatrix(float aspectRatio)
        => Matrix4X4.CreatePerspectiveFieldOfView(
               DegToRad(FovDegrees), aspectRatio, 0.1f, 100f);

    public void Look(float deltaX, float deltaY)
    {
        _yaw += deltaX * MouseSensitivity;
        _pitch -= deltaY * MouseSensitivity;          // moving the mouse up looks up
        _pitch = Math.Clamp(_pitch, -89f, 89f);       // no somersaults
        UpdateVectors();
    }

    private void UpdateVectors()
    {
        float yaw = DegToRad(_yaw);
        float pitch = DegToRad(_pitch);

        Vector3D<float> front;
        front.X = MathF.Cos(yaw) * MathF.Cos(pitch);
        front.Y = MathF.Sin(pitch);
        front.Z = MathF.Sin(yaw) * MathF.Cos(pitch);

        Front = Vector3D.Normalize(front);
        Right = Vector3D.Normalize(Vector3D.Cross(Front, WorldUp));
        Up = Vector3D.Normalize(Vector3D.Cross(Right, Front));
    }

    private static float DegToRad(float degrees) => degrees * (MathF.PI / 180f);
}