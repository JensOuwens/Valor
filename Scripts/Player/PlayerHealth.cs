using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Valor;

public partial class PlayerHealth
{
    private float currentBreakchance;
    private float breakChanceMultiplier = 0.5f;
    private float breakchanceThreshold;
    
    private float currentItemLossMultiplier;
    private float minItemsLost;
    private float maxItemsLost;
    
    private float currentVelocityMultiplier;
    private float minLaunchVelocity;
    private float maxLaunchVelocity;
    
    private float minhealth;
    private List<ItemData> currentHealth = new List<ItemData>();

    private Node3D player;
    
    public PlayerHealth(Node3D player)
    {
        this.player = player;
    }

    public void AddHealth(ItemData item)
    {
        //add health to collection
        currentHealth.Add(item);
    }
    
    public void Damage(int amount, Vector3 hitDirection, Vector3 hitPoint)
    {
        int health = currentHealth.Count;

        //calculate the amount of items
        float itemsDropped = amount * currentItemLossMultiplier;
        itemsDropped = Mathf.Min(itemsDropped, maxLaunchVelocity);
        
        //calculate the item throw speed
        float currentVelocity = amount * currentVelocityMultiplier;
        currentVelocity = Mathf.Min(currentVelocity, maxLaunchVelocity);

        //apply damage
        //call dropitems the amount of times
        for (int i = 0; i < itemsDropped; i++)
        {
            if (currentHealth.Count == 0)
            {
                Die();
                return;
            }
            
            DropItems(currentHealth[^1], currentVelocity, hitDirection, hitPoint);
            currentHealth.RemoveAt((currentHealth.Count - 1));   
        }
    }

    public void Die()
    {
        
    }

    private void DropItems(ItemData item, float velocity, Vector3  hitDirection, Vector3 hitPoint)
    {
        //calculate destroy chance
        if (currentHealth.Count <= breakchanceThreshold)
            currentBreakchance = 0f;
        else
        {
            currentBreakchance = (currentHealth.Count - minhealth) * breakChanceMultiplier;
            currentBreakchance = Mathf.Clamp(currentBreakchance, 0f, 1f);
        }
        // run destroy chance
        
        // if destroy, add something to the item?
        
        // instantiate object
        RigidBody3D currentItem = item.InstantiateItem() as RigidBody3D;

        if (currentItem == null)
            return;

        player.GetTree().CurrentScene.AddChild(currentItem);
        
        currentItem.GlobalPosition = hitPoint;
        
        Vector3 launchDirection = hitDirection.Normalized();
        
        RandomNumberGenerator rng = new RandomNumberGenerator();

        Vector3 randomOffset = new Vector3(
            rng.RandfRange(-0.3f, 0.3f),
            rng.RandfRange(0.0f, 0.5f),
            rng.RandfRange(-0.3f, 0.3f)
        );

        launchDirection += randomOffset;
        launchDirection = launchDirection.Normalized();
        
        currentItem.ApplyCentralImpulse(launchDirection * velocity);
    }
    
}
