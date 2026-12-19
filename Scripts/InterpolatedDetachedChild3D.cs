using Godot;

namespace Valor;

public partial class InterpolatedDetachedChild3D : DetachedChild3D
{
    [Export] public float translateSpeed = 1;
    [Export] public float rotateSpeed = 1;
    [Export] public float scaleSpeed = 1;

    protected override void UpdateTransform(double delta, Transform3D targetTransform)
    {
        if (!this.shouldConformToParent || this.parent == null || !IsInsideTree()) return;

        float dt = (float)delta;

        // 1. Position (Global)
        Vector3 targetOrigin = targetTransform.Origin;
        this.GlobalPosition = this.translateSpeed >= 1f
            ? targetOrigin
            : this.GlobalPosition.Lerp(targetOrigin, GetLerpFactor(this.translateSpeed, dt));

        // 2. Rotation & Scale (GlobalBasis)
        Basis currentBasis = this.GlobalBasis;
        Vector3 currentScale = currentBasis.Scale;
        Quaternion currentRot = currentBasis.GetRotationQuaternion().Normalized();

        Basis targetBasis = targetTransform.Basis;
        Vector3 targetScale = targetBasis.Scale;
        Quaternion targetRot = targetBasis.GetRotationQuaternion().Normalized();

        Quaternion nextRot = this.rotateSpeed >= 1f
            ? targetRot
            : currentRot.Slerp(targetRot, GetLerpFactor(this.rotateSpeed, dt));

        Vector3 nextScale = this.scaleSpeed >= 1f
            ? targetScale
            : currentScale.Lerp(targetScale, GetLerpFactor(this.scaleSpeed, dt));

        this.GlobalBasis = new Basis(nextRot).Scaled(nextScale);
    }

    private static float GetLerpFactor(float speed, float delta)
    {
        float clampedSpeed = Mathf.Clamp(speed, 0f, 1f);
        float rate = clampedSpeed * 20f;
        return 1f - Mathf.Exp(-rate * delta);
    }
}