namespace Valor;

using Godot;
using System;

/// <summary>
/// scriptable object for items. the template
/// </summary>
[GlobalClass]
public partial class ItemData : Resource
{
	[Export] public string Item_Name;
	[Export] public Texture2D Item_Icon;
	[Export] public PackedScene Item_Model;
	[Export] public string Item_Description;
	[Export] public ItemType  Item_Type;
	
	public ItemData() : this(null, null, null, ItemType.JunkItem) {}

	public ItemData(string itemName, Texture2D itemIcon, string itemDescription, ItemType itemType)
	{
		this.Item_Name = itemName;
		this.Item_Icon = itemIcon;
		this.Item_Description = itemDescription;
		this.Item_Type = itemType;
	}
	
	public Node InstantiateItem()
	{
		if (Item_Model == null)
		{
			GD.PrintErr($"Item {Item_Name} has no model assigned!");
			return null;
		}

		return Item_Model.Instantiate();
	}
}
