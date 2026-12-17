using Godot;

namespace Valor;

public partial class PlayerCamera : Camera3D
{
    [Export] private Node3D player;
    [Export] private float speed = 10.0f;
    [Export] private float minDistance = 0.1f;

    private Vector3 offset;

    public override void _Ready()
    {
        if (this.player != null)
            this.offset = this.GlobalPosition - this.player.GlobalPosition;
        else
            GD.PrintErr("Player node is not assigned in the Camera Inspector");
    }

    public override void _Process(double delta)
    {
        if (this.player == null) return;

        Vector3 targetPosition = GetTargetPosition();
        
        if (this.GlobalPosition.DistanceSquaredTo(targetPosition) < this.minDistance) return;

        // Smoothly lerp towards the target position.
        float weight = 1.0f - Mathf.Exp(-this.speed * (float)delta);
        this.GlobalPosition = this.GlobalPosition.Lerp(targetPosition, weight);
    }

    private Vector3 GetTargetPosition() => this.player.GlobalPosition + this.offset;
}