using System;
using Godot;
using Valor.AnimationUtil;

namespace Valor;

/// <summary>
/// Holds player visual helper functions
/// </summary>
public partial class PlayerVisual : DetachedChild3D
{
    public enum EPlayerAnimNames
    {
        Idle,
        Walk,
        UseBag,
        Dodge,
        Attack,
        AttackOne,
        AttackTwo
    }

    public struct PlayerAnimation
    {
        public EPlayerAnimNames name;
        public int priority;
        public double duration;
        public Action callback;
    }
    
    [Export] private AnimationPlayer animationPlayer;
    [Export] private AnimationFunctionBank functionBank;
    
    [Export] private Node3D handOne;
    // [Export] private Node3D handTwo;
    private PlayerAnimation currentAnimation;

    public override void _Ready()
    {
        if (!CanPlayAnimation()) return;
        this.animationPlayer.AnimationFinished += AnimationPlayerOnAnimationFinished;
    }

    private bool CanPlayAnimation() => this.animationPlayer != null;
    private bool CanAddToHand(Node3D hand) => hand != null && hand.GetChildCount() == 0;
    
    public void AddItemToHandOne(Node3D newItem) => AddItemToHand(this.handOne, newItem);
    // public void AddItemToHandTwo(Node3D newItem) => AddItemToHand(this.handTwo, newItem);
    private void AddItemToHand(Node3D hand, Node3D newItem)
    {
        if (newItem == null)
        {
            GD.PrintErr("Provided item is null");
            return;
        }

        if (CanAddToHand(hand)) hand.AddChild(newItem);
        else GD.PrintErr("hand is not assigned");
    }
    
    // TODO: Remove Item from hand func

    public void PlayAnim(PlayerAnimation animation)
    {
        if (!CanPlayAnimation()) return;
        if (animation.priority < this.currentAnimation.priority) return;
        this.currentAnimation = animation;

        string animString = AnimEnumToString(this.currentAnimation.name);
        
        if (this.currentAnimation.callback != null) 
            this.functionBank.RegisterFunction(animString, this.currentAnimation.callback);
        
        switch (this.currentAnimation.name)
        {
            case EPlayerAnimNames.Idle:
            case EPlayerAnimNames.Walk:
            case EPlayerAnimNames.UseBag:
            case EPlayerAnimNames.Dodge:
            case EPlayerAnimNames.Attack:
            case EPlayerAnimNames.AttackOne:
            case EPlayerAnimNames.AttackTwo:
                PlayAnimationWithDuration(animString, this.currentAnimation.duration);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
    
    private void PlayAnimationWithDuration(string animName, double targetDuration)
    {
        double customSpeed = 1.0f;

        // If a specific duration is requested (non 0 duration), compute speed scale
        if (targetDuration > 0.0f)
        {
            Animation anim = this.animationPlayer.GetAnimation(animName);
            if (anim != null && anim.Length > 0.0f) 
                customSpeed = anim.Length / targetDuration;
        }

        this.animationPlayer.Play(animName, customBlend: 0.2f, customSpeed: (float)customSpeed);
    }

    private static string AnimEnumToString(EPlayerAnimNames name)
    {
        return name switch
        {
            EPlayerAnimNames.Idle => "Armature|Idle",
            EPlayerAnimNames.Walk => "Armature|Walk",
            EPlayerAnimNames.UseBag => "Armature|UseBag",
            EPlayerAnimNames.Dodge => "Armature|Dodgeroll",
            EPlayerAnimNames.Attack => "Armature|Attack_0",
            EPlayerAnimNames.AttackOne => "Armature|Attack_1",
            EPlayerAnimNames.AttackTwo => "Armature|Attack_2",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
    
    private static EPlayerAnimNames AnimStringToEnum(string name)
    {
        return name switch
        {
            "Armature|Idle" or "Idle" => EPlayerAnimNames.Idle,
            "Armature|Walk" or "Walk" => EPlayerAnimNames.Walk,
            "Armature|UseBag" or "UseBag" => EPlayerAnimNames.UseBag,
            "Armature|Dodgeroll" or "Dodgeroll" => EPlayerAnimNames.Dodge,
            "Armature|Attack_0" or "Attack_0" => EPlayerAnimNames.Attack,
            "Armature|Attack_1" or "Attack_1" => EPlayerAnimNames.AttackOne,
            "Armature|Attack_2" or "Attack_2" => EPlayerAnimNames.AttackTwo,
            _ => throw new ArgumentOutOfRangeException()
        };
    }
    
    private void AnimationPlayerOnAnimationFinished(StringName animName)
    {
        if (AnimStringToEnum(animName) == this.currentAnimation.name) 
            this.currentAnimation.priority = 0;
    }
}