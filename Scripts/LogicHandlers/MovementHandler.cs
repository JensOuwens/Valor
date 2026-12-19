using Godot;

namespace Valor;

/// <summary>
/// this class handles player movement logic
/// </summary>
public class MovementHandler : IHandler
{
	private readonly PlayerBlackboard blackboard;
	private double lastDelta;

	public MovementHandler(PlayerBlackboard blackboard) => this.blackboard = blackboard;

	public void OnCLick(CommandContext context) => OnHold(context);

	public void OnHold(CommandContext context)
	{
		CharacterBody3D player = this.blackboard.Player;
		if (player == null || this.blackboard.IsDodging) // TODO player shouldn't be able to move when using heal item (animation doesnt account for it)
			return;

		Vector3 direction = context.Direction.Normalized();
		
		MovementAcceleration(direction, player);
		UpdateVisualRotation(direction);
	}

	private void MovementAcceleration(Vector3 direction, CharacterBody3D player)
	{
		float currentSpeed = player.Velocity.Length();
		Vector3 targetVelocity = GetTargetVelocity(direction, player);

		float rate;
		if (currentSpeed < 0.05f)
			rate = this.blackboard.Acceleration;
		else
		{
			float turnStrength = player.Velocity.Normalized().Dot(direction);
			
			const float maxTurnAlignment = 1f;
			const float minTurnAlignment = -1f;
			
			const float alignmentRange = maxTurnAlignment - minTurnAlignment;
			
			const float minTurnFactor = 0f;
			const float maxTurnFactor = 1f;

			float turnAmount = Mathf.Clamp(
				(maxTurnAlignment - turnStrength) / alignmentRange,
				minTurnFactor,
				maxTurnFactor);
			
			rate = Mathf.Lerp(this.blackboard.Acceleration, this.blackboard.TurnAcceleration, turnAmount);
		}

		MoveToward(player, targetVelocity, rate);
	}

	private Vector3 GetTargetVelocity(Vector3 direction, CharacterBody3D player)
	{
		Vector3 targetVelocity = direction * this.blackboard.MoveSpeed;
		
		float currentVelocityMagnitude = player.Velocity.Length();
		if (currentVelocityMagnitude > targetVelocity.Length())
		{
			float preservedMagnitudeSize = (currentVelocityMagnitude * this.blackboard.MomentumPreservation);
			return targetVelocity.Normalized() * preservedMagnitudeSize;
		}
		
		return targetVelocity;
	}
	
	private void MoveToward(CharacterBody3D player, Vector3 targetVelocity, float rate) => 
		player.Velocity = player.Velocity.MoveToward(targetVelocity, rate * (float)this.lastDelta);
	
	private void UpdateVisualRotation(Vector3 direction)
	{
		PlayerVisual visual = this.blackboard.PlayerVisual;
		if (visual == null) return;
		
		Quaternion targetRotation = Quaternion.FromEuler(
			new Vector3(0f, new Vector2(direction.Z, direction.X).Angle(), 0f));
		
		float speed = this.blackboard.TurnAcceleration;
		double weight = 1.0f - Mathf.Exp(-speed * this.lastDelta);
		
		Quaternion newRotation = visual.Quaternion.Slerp(targetRotation, (float)weight);
		visual.SetRotationOffset(newRotation.GetEuler());
	}
	
	public void OnRelease(CommandContext context) { }
	
	public void Tick(double delta)
	{
		this.lastDelta = delta;
		this.blackboard.Player?.MoveAndSlide();
	}
}