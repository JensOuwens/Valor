using System;
using System.Collections.Generic;
using Godot;
using Range = Godot.Range;

namespace Valor.UI;

[Tool, GlobalClass]
public partial class HealthBarUi : Range
{
    private bool markedDirty = true;
    private bool delegatesConnected;

    private Node3D playerScriptRef;
    [Export]
    public Node3D PlayerScriptRef
    {
        get => this.playerScriptRef;
        set
        {
            if (this.playerScriptRef == value) return;
            this.playerScriptRef = value;
            this.markedDirty = true;
        }
    }
    private PlayerBlackboard playerBlackboardRef;

    private Godot.Collections.Array<HealthBarItem> textureItems = [];
    [Export]
    public Godot.Collections.Array<HealthBarItem> TextureItems
    {
        get => this.textureItems;
        set
        {
            if (this.textureItems == value) return;
            this.textureItems = value;
            this.markedDirty = true;
        }
    }

    private string seed;
    [Export]
    public string Seed
    {
        get => this.seed;
        set
        {
            if (this.seed == value) return;
            this.seed = value;
            this.markedDirty = true;
        }
    }

    private float itemScale = 1;
    [Export]
    public float ItemScale
    {
        get => this.itemScale;
        set
        {
            if (Mathf.IsEqualApprox(this.itemScale, value)) return;
            this.itemScale = value;
            this.markedDirty = true;
        }
    }

    private Vector2 barPadding = new(8, 8);
    [Export]
    public Vector2 BarPadding
    {
        get => this.barPadding;
        set
        {
            if (this.barPadding.IsEqualApprox(value)) return;
            this.barPadding = value;
            this.markedDirty = true;
        }
    }

    private Vector2 xOffset = new(0.25f, 0.5f);
    [Export]
    private Vector2 XOffset
    {
        get => this.xOffset;
        set
        {
            if (this.xOffset.IsEqualApprox(value)) return;
            this.xOffset = value;
            this.markedDirty = true;
        }
    }

    private TextureRect maskSourceRect;
    [Export]
    public TextureRect MaskSourceRect
    {
        get => this.maskSourceRect;
        set
        {
            if (this.maskSourceRect == value) return;
            this.maskSourceRect = value;
            this.markedDirty = true;
        }
    }

    private Texture2D maskTexture;
    [Export]
    public Texture2D MaskTexture
    {
        get => this.maskTexture;
        set
        {
            if (this.maskTexture == value) return;
            this.maskTexture = value;
            this.markedDirty = true;
        }
    }

    private Shader maskShader;
    [Export]
    public Shader MaskShader
    {
        get => this.maskShader;
        set
        {
            if (this.maskShader == value) return;
            this.maskShader = value;
            this.markedDirty = true;
        }
    }

    private bool useRedChannel;
    [Export]
    public bool UseRedChannel
    {
        get => this.useRedChannel;
        set
        {
            if (this.useRedChannel == value) return;
            this.useRedChannel = value;
            this.markedDirty = true;
        }
    }

    private ShaderMaterial shaderMaterial;
    private Rect2 prevMaskGlobalRect;
    private Texture2D prevSourceRectTexture;

    private double prevValue;
    private double prevMin;
    private double prevMax;
    private double prevStep;
    private double prevPage;

    public override void _EnterTree()
    {
        base._EnterTree();
        ConnectDelegates();
        this.markedDirty = true;
    }

    public override void _Ready()
    {
        base._Ready();
        ConnectDelegates();
        SnapshotRangeState();
        SnapshotMaskRectState();
        EnsureShaderMaterial();
        SyncShaderParameters();
        this.markedDirty = true;
        SetProcess(true);
    }

    public override void _ExitTree()
    {
        DisconnectDelegates();
        base._ExitTree();
    }

    private void ConnectDelegates()
    {
        if (this.delegatesConnected) return;
        this.ValueChanged += OnRangeValueChanged;
        this.Resized += OnResized;
        this.delegatesConnected = true;
    }

    private void DisconnectDelegates()
    {
        if (!this.delegatesConnected) return;
        this.ValueChanged -= OnRangeValueChanged;
        this.Resized -= OnResized;
        this.delegatesConnected = false;
    }

    private void OnResized() => this.markedDirty = true;

    private void OnRangeValueChanged(double newValue)
    {
        if (Mathf.IsEqualApprox(this.prevValue, newValue)) return;
        this.prevValue = newValue;
        this.markedDirty = true;
    }

    public override bool _Set(StringName property, Variant value)
    {
        bool changed = base._Set(property, value);

        if (property == Range.PropertyName.MinValue ||
            property == Range.PropertyName.MaxValue ||
            property == Range.PropertyName.Step ||
            property == Range.PropertyName.Page ||
            property == Range.PropertyName.Value)
        {
            this.markedDirty = true;
        }

        return changed;
    }

    public override void _Process(double delta)
    {
        if (HasRangeChanged())
        {
            SnapshotRangeState();
            this.markedDirty = true;
        }

        if (HasMaskRectChanged())
        {
            SnapshotMaskRectState();
            this.markedDirty = true;
        }

        if (this.PlayerScriptRef is PlayerScript { Blackboard: not null } player)
        {
            this.playerBlackboardRef = player.Blackboard;

            if (!Mathf.IsEqualApprox(this.MaxValue, this.playerBlackboardRef.MaxHealth) ||
                !Mathf.IsEqualApprox(this.Value, this.playerBlackboardRef.CurrentHealth))
            {
                this.MaxValue = this.playerBlackboardRef.MaxHealth;
                this.Value = this.playerBlackboardRef.CurrentHealth;
                SnapshotRangeState();
                this.markedDirty = true;
            }
        }

        if (!this.markedDirty)
        {
            base._Process(delta);
            return;
        }

        EnsureShaderMaterial();
        SyncShaderParameters();
        QueueRedraw();
        this.markedDirty = false;

        base._Process(delta);
    }

    private bool HasMaskRectChanged()
    {
        if (this.MaskSourceRect == null || !IsInstanceValid(this.MaskSourceRect))
            return this.prevMaskGlobalRect != default || this.prevSourceRectTexture != null;

        Rect2 currentRect = this.MaskSourceRect.GetGlobalRect();
        return !currentRect.Position.IsEqualApprox(this.prevMaskGlobalRect.Position) ||
               !currentRect.Size.IsEqualApprox(this.prevMaskGlobalRect.Size) ||
               this.MaskSourceRect.Texture != this.prevSourceRectTexture;
    }

    private void SnapshotMaskRectState()
    {
        if (this.MaskSourceRect == null || !IsInstanceValid(this.MaskSourceRect))
        {
            this.prevMaskGlobalRect = default;
            this.prevSourceRectTexture = null;
            return;
        }

        this.prevMaskGlobalRect = this.MaskSourceRect.GetGlobalRect();
        this.prevSourceRectTexture = this.MaskSourceRect.Texture;
    }

    private void EnsureShaderMaterial()
    {
        if (this.MaskShader == null)
        {
            if (this.shaderMaterial != null) this.shaderMaterial.Shader = null;
            return;
        }

        this.shaderMaterial ??= new ShaderMaterial();

        if (this.shaderMaterial.Shader != this.MaskShader) this.shaderMaterial.Shader = this.MaskShader;
        if (this.Material != this.shaderMaterial) this.Material = this.shaderMaterial;
    }

    private bool HasRangeChanged()
    {
        return !Mathf.IsEqualApprox(this.prevValue, this.Value) ||
               !Mathf.IsEqualApprox(this.prevMin, this.MinValue) ||
               !Mathf.IsEqualApprox(this.prevMax, this.MaxValue) ||
               !Mathf.IsEqualApprox(this.prevStep, this.Step) ||
               !Mathf.IsEqualApprox(this.prevPage, this.Page);
    }

    private void SnapshotRangeState()
    {
        this.prevValue = this.Value;
        this.prevMin = this.MinValue;
        this.prevMax = this.MaxValue;
        this.prevStep = this.Step;
        this.prevPage = this.Page;
    }

    private void SyncShaderParameters()
    {
        if (this.shaderMaterial == null) return;

        bool hasRect = this.MaskSourceRect != null && IsInstanceValid(this.MaskSourceRect);
        Texture2D activeMask = hasRect && this.MaskSourceRect.Texture != null
            ? this.MaskSourceRect.Texture
            : this.MaskTexture;

        this.shaderMaterial.SetShaderParameter("mask_texture", activeMask);
        this.shaderMaterial.SetShaderParameter("use_red_channel", this.UseRedChannel);
        this.shaderMaterial.SetShaderParameter("has_mask_rect", hasRect);

        if (!hasRect) return;
        Rect2 rect = this.MaskSourceRect.GetGlobalRect();
        this.shaderMaterial.SetShaderParameter(
            "mask_rect",
            new Vector4(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y)
        );
    }

    private struct ItemInstance
    {
        public Color modulateColor = Colors.White;
        public Texture2D texture;
        public Vector2 size;

        public ItemInstance(Color modulate, Texture2D texture = null, Vector2 size = default)
        {
            this.modulateColor = modulate;
            this.texture = texture;
            this.size = size;
        }
    }

    public override void _Draw()
    {
        double span = this.MaxValue - this.MinValue;
        float ratio = span > 0.0
            ? Mathf.Clamp((float)((this.Value - this.MinValue) / span), 0f, 1f)
            : 0f;
        Vector2 sizeBar = new(this.Size.X, this.Size.Y);
        GD.Print($"{MaxValue} - {MinValue},  {Ratio}, {Value}");
        if (this.TextureItems.Count <= 0 || sizeBar.X <= 0f || sizeBar.Y <= 0f || Value <= 0f) return;
        GD.Print("Redoing");

        List<ItemInstance> instances = [];
        foreach (HealthBarItem item in this.textureItems)
        {
            for (int i = 0; i < item.chance; i++)
                instances.Add(new ItemInstance(item.modulateColor, item.texture, item.size));
        }

        if (instances.Count == 0) return;

        float minX = this.BarPadding.X;
        float minY = this.BarPadding.Y;
        float maxX = Mathf.Max(minX, sizeBar.X - this.BarPadding.X);
        float maxY = Mathf.Max(minY, sizeBar.Y - this.BarPadding.Y);
        float stopX = Mathf.Lerp(minX, maxX, ratio);

        RandomNumberGenerator rng = SeededRng.CreateRng(this.Seed);

        // Pass 1: left to right, starting at the bottom and moving up first
        float firstItemHeight = instances[0].size.Y * this.ItemScale;
        Vector2 bottomStart = new(minX, Mathf.Max(minY, maxY - firstItemHeight));
        DrawItemPass(instances, rng, bottomStart, movingDown: false, minX, minY, maxY, stopX);

        // Pass 2: left to right, starting at the top and moving down first
        Vector2 topStart = new(minX, minY);
        DrawItemPass(instances, rng, topStart, movingDown: true, minX, minY, maxY, stopX);
    }

    private void DrawItemPass(
        List<ItemInstance> instances,
        RandomNumberGenerator rng,
        Vector2 startPos,
        bool movingDown,
        float minX,
        float minY,
        float maxY,
        float stopX)
    {
        Vector2 currentPos = startPos;

        while (true)
        {
            ItemInstance item = instances[rng.RandiRange(0, instances.Count - 1)];
            if (item.texture == null) break;

            Vector2 sizeItem = item.size * this.ItemScale;
            Rect2 bounds = new(currentPos, sizeItem);
            DrawTextureRect(item.texture, bounds, tile: false, modulate: item.modulateColor);

            float stepX = Mathf.Max(1f, sizeItem.X * rng.RandfRange(this.XOffset.X, this.XOffset.Y));
            float stepY = sizeItem.Y * (movingDown ? 1f : -1f);
            currentPos += new Vector2(stepX, stepY);

            if (movingDown && currentPos.Y + sizeItem.Y > maxY)
            {
                currentPos.Y = Mathf.Max(minY, maxY - sizeItem.Y);
                movingDown = false;
            }
            else if (!movingDown && currentPos.Y < minY)
            {
                currentPos.Y = minY;
                movingDown = true;
            }

            if (currentPos.X > stopX) break;
        }
    }
}