using Godot;

public partial class RTSCamera : Camera2D
{
	[Export] public float MoveSpeed = 500f;
	[Export] public float ZoomStep = 0.1f;
	[Export] public float MinZoom = 0.5f;
	[Export] public float MaxZoom = 2.0f;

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

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton mouseButton || !mouseButton.Pressed)
			return;

		if (mouseButton.ButtonIndex == MouseButton.WheelUp)
		{
			ApplyZoom(-ZoomStep);
		}
		else if (mouseButton.ButtonIndex == MouseButton.WheelDown)
		{
			ApplyZoom(ZoomStep);
		}
	}

	private void ApplyZoom(float delta)
	{
		float next = Mathf.Clamp(Zoom.X + delta, MinZoom, MaxZoom);
		Zoom = new Vector2(next, next);
	}
}
