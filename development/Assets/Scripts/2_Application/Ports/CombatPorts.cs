namespace Tartarus.Application.Ports
{
    public interface IHUDViewPort
    {
        void SetObjective(string zoneTitle, string objectiveText, int remainingEnemies, int totalEnemies);
        void SetPlayerHealth(float current, float max);
        void SetBossHealth(bool visible, string bossName, float current, float max, int phase);
        void ShowHitmarker(bool isCritical);
        void ShowBanner(string title, string subtitle, float durationSeconds);
        void ShowMissionResult(bool victory);
    }

    public interface IAudioPort
    {
        void PlayHitConfirm(bool isCritical);
        void PlayGateOpen();
        void PlayBossPhaseChange();
        void PlayMissionClear();
    }
}
