using UnityEngine.InputSystem;

public class ShieldSkillInput : SkillInput
{
    public override string Label => "SPACE";

    public override void Update(float deltaTime)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        
        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            AudioManager.PlayAudio(SoundEffect.PLAYER_RAISESHIELD);
            Complete();
        } 
    }
}