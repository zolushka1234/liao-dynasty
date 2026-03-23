using Godot;

public partial class RTSCamera : Camera2D
{
	[Export] public float MoveSpeed = 500f;

	public override void _Process(double delta)
	{
		Vector2 input = Vector2.Zero;

		if (Input.IsActionPressed("ui_left"))
			input.X -= 1;
		if (Input.IsActionPressed("ui_right"))
			input.X += 1;
		if (Input.IsActionPressed("ui_up"))
			input.Y -= 1;
		if (Input.IsActionPressed("ui_down"))
			input.Y += 1;

		if (input != Vector2.Zero)
		{
			Position += input.Normalized() * MoveSpeed * (float)delta;
		}
	}
}
