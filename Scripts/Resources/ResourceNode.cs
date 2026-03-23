using Godot;

public partial class ResourceNode : StaticBody2D
{
	public enum ResourceType
	{
		Gold,
		Lumber
	}

	[Export] public ResourceType Type = ResourceType.Gold;
	[Export] public int Amount = 500;
	[Export] public bool DestroyWhenDepleted = true;

	private Label _amountLabel;

	public override void _Ready()
	{
		AddToGroup("resource_nodes");
		_amountLabel = GetNodeOrNull<Label>("AmountLabel");
		UpdateLabel();
	}

	public int Harvest(int requested)
	{
		if (requested <= 0 || Amount <= 0)
			return 0;

		int gathered = Mathf.Min(requested, Amount);
		Amount -= gathered;
		UpdateLabel();

		if (Amount <= 0 && DestroyWhenDepleted)
			QueueFree();

		return gathered;
	}

	public bool IsDepleted()
	{
		return Amount <= 0;
	}

	private void UpdateLabel()
	{
		if (_amountLabel == null)
			return;

		_amountLabel.Text = $"{Type}: {Amount}";
	}
}
