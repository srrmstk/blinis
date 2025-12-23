using Godot;
using System;
using System.Collections.Generic;

public partial class Player : CharacterBody3D
{
    private static string _pickupAreaName = "PickupArea";

    public AnimationPlayer animationPlayer;
    private PlayerAnimationState animationState = PlayerAnimationState.Idle;

    [Export] public bool IsFirstPlayer = true;
    public const float Speed = 3f;

    [Export] public Node3D HandSlot;
    private RigidBody3D _heldItem;
    private readonly List<RigidBody3D> _nearbyItems = [];

    public override void _Ready()
    {
        var area = GetNode<Area3D>(_pickupAreaName);
        area.BodyEntered += OnBodyEntered;
        area.BodyExited += OnBodyExited;

        animationPlayer = FindChild("AnimationPlayer") as AnimationPlayer;
    }

    private void OnBodyEntered(Node3D body)
    {
        if (body is RigidBody3D item)
            _nearbyItems.Add(item);
    }

    private void OnBodyExited(Node3D body)
    {
        if (body is RigidBody3D item)
            _nearbyItems.Remove(item);
    }

    public override void _Process(double delta)
    {
        if ((IsFirstPlayer && Input.IsActionJustPressed(InputMap.P1Interact)) || (!IsFirstPlayer && Input.IsActionJustPressed(InputMap.P2Interact)))
        {
            if (_heldItem != null)
                Drop();
            else
                TryPickUp();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector3 velocity = Velocity;

        if (!IsOnFloor())
        {
            velocity += GetGravity() * (float)delta;
        }

        Vector2 inputDir = IsFirstPlayer
            ? Input.GetVector(InputMap.P1Left, InputMap.P1Right, InputMap.P1Up, InputMap.P1Down)
            : Input.GetVector(InputMap.P2Left, InputMap.P2Right, InputMap.P2Up, InputMap.P2Down);
        Vector3 direction = new Vector3(inputDir.X, 0, inputDir.Y).Normalized();
        if (direction != Vector3.Zero)
        {
            if (_heldItem != null)
            {
                animationPlayer.Play("walk-holding-both");
            }
            else
            {
                animationPlayer.Play("walk");
            }
            Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Z), 0);
            velocity.X = direction.X * Speed;
            velocity.Z = direction.Z * Speed;
        }
        else
        {
            if (_heldItem != null)
            {
                animationPlayer.Play("holding-both");
            }
            else
            {
                animationPlayer.Play("static");
            }
            velocity.X = Mathf.MoveToward(Velocity.X, 0, Speed);
            velocity.Z = Mathf.MoveToward(Velocity.Z, 0, Speed);
        }

        Velocity = velocity;
        MoveAndSlide();
    }


    private void TryPickUp()
    {
        var item = GetClosestItem();
        if (item != null)
            PickUp(item);
    }

    private RigidBody3D GetClosestItem()
    {
        if (_nearbyItems.Count == 0)
            return null;

        RigidBody3D closest = null;
        float bestDist = float.MaxValue;

        foreach (var item in _nearbyItems)
        {
            float d = GlobalPosition.DistanceSquaredTo(item.GlobalPosition);
            if (d < bestDist)
            {
                bestDist = d;
                closest = item;
            }
        }

        return closest;
    }

    private void PickUp(RigidBody3D item)
    {
        _heldItem = item;

        item.Freeze = true;
        item.LinearVelocity = Vector3.Zero;
        item.AngularVelocity = Vector3.Zero;
        item.CollisionLayer = 0;
        item.CollisionMask = 0;

        item.GetParent().RemoveChild(item);
        HandSlot.AddChild(item);
        item.Transform = Transform3D.Identity;
        item.RotateY(Mathf.Pi);

        animationPlayer.Play("holding-both");
    }

    private void Drop()
    {
        var item = _heldItem;
        _heldItem = null;

        HandSlot.RemoveChild(item);
        GetParent().AddChild(item);
        item.GlobalPosition = HandSlot.GlobalPosition;
        item.Rotation = Rotation;
        item.RotateY(Mathf.Pi);

        item.Freeze = false;
        item.CollisionLayer = (uint)PhysicsLayer.Items;
        item.CollisionMask = (uint)PhysicsLayer.World;
    }
}
