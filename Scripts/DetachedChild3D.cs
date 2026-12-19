using Godot;

namespace Valor;

public partial class DetachedChild3D : Node3D
{
    [Export] protected Node3D parent;
    
    [Export] protected Vector3 offset;
    [Export] protected Vector3 rotationOffset;
    [Export] protected Vector3 scaleOffset = Vector3.One;

    protected bool shouldConformToParent = false;

    private Transform3D target;

    public override void _Process(double delta) => UpdateTransform(delta, GetNewTransform());

    protected virtual void UpdateTransform(double delta, Transform3D targetTransform)
    {
        if (!this.shouldConformToParent || this.parent == null || !IsInsideTree()) return;
        
        Basis cleanBasis = targetTransform.Basis.Orthonormalized();
        this.GlobalPosition = targetTransform.Origin;
        this.Quaternion = targetTransform.Basis.GetRotationQuaternion();
        this.GlobalBasis = cleanBasis.Scaled(targetTransform.Basis.Scale);
    }

    protected virtual Transform3D GetNewTransform()
    {
        Basis parentBasis = this.parent.GlobalBasis;
        Basis offsetRotation = Basis.FromEuler(this.rotationOffset);
        Basis targetBasis = (parentBasis * offsetRotation).Orthonormalized();
        targetBasis = targetBasis.Scaled(parentBasis.Scale * this.scaleOffset);

        this.target.Origin = this.parent.GlobalTransform * this.offset;
        this.target.Basis = targetBasis;
        return this.target;
    }

    public void SetDetachedParent(Node3D parent) => this.parent = parent;
    public void EnableConformToParent() => this.shouldConformToParent = true;
    public void DisableConformToParent() => this.shouldConformToParent = false;
    
    public void SetRotationOffset(Vector3 rotation) => this.rotationOffset = rotation;
}