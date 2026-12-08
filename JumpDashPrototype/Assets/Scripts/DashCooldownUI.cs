using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DashCooldownUI : MonoBehaviour
{
    public PlayerController player;
    public Image dashBar;
    public TMP_Text statusText;

    private int lastState = -1;
    private int lastTenths = -1;

    private void Update()
    {
        if (player == null)
        {
            if (dashBar != null)
                dashBar.fillAmount = 0f;
            if (statusText != null)
                statusText.text = GameLocalization.Translate("DASH UNAVAILABLE");
            return;
        }

        float cooldown = Mathf.Max(0f, player.dashCooldown);
        float remaining = Mathf.Max(0f, player.dashCooldownTimer);
        bool ready = cooldown <= 0f || remaining <= 0f;

        if (dashBar != null)
            dashBar.fillAmount = cooldown <= 0f ? 1f : Mathf.Clamp01(1f - remaining / cooldown);

        if (statusText == null)
            return;

        int state = player.IsDashing ? 0 : player.DashEndedRemaining > 0f ? 1 : ready ? 2 : 3;
        int tenths = state == 3 ? Mathf.CeilToInt(remaining * 10f) : 0;
        if (state == lastState && tenths == lastTenths)
            return;

        lastState = state;
        lastTenths = tenths;
        string label = state switch
        {
            0 => "DASH ACTIVE",
            1 => "DASH ENDED",
            2 => "DASH READY",
            _ => "RECHARGING  " + (tenths * .1f).ToString("0.0") + "s"
        };
        statusText.text = GameLocalization.Translate(label);
        statusText.color = state == 1 ? new Color(1f, .82f, .40f) : ready ? SnowUIFactory.Cyan : SnowUIFactory.Ice;
    }
}
