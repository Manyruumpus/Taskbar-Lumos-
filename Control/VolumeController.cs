using System;
using NAudio.CoreAudioApi;

namespace TaskbarLumos.Control
{
    public sealed class VolumeController
    {
        // Keep old API so existing MainWindow code doesn't break yet.
        public bool TryAdjustMasterVolume(int wheelDelta, out string message)
        {
            return TryAdjustMasterVolume(wheelDelta, stepPercent: 2, out _, out message);
        }

        // New API: uses stepPercent (1..25) and returns newPercent (0..100) for OSD.
        public bool TryAdjustMasterVolume(int wheelDelta, int stepPercent, out int newPercent, out string message)
        {
            newPercent = 0;
            message = "";

            try
            {
                stepPercent = Math.Clamp(stepPercent, 1, 25);

                using var enumerator = new MMDeviceEnumerator();
                using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

                float current = device.AudioEndpointVolume.MasterVolumeLevelScalar; // 0..1
                int direction = Math.Sign(wheelDelta);

                float step = stepPercent / 100f;
                float next = current + direction * step;
                next = Math.Clamp(next, 0f, 1f);

                device.AudioEndpointVolume.MasterVolumeLevelScalar = next;

                newPercent = (int)Math.Round(next * 100);
                int curPercent = (int)Math.Round(current * 100);

                message = $"Volume {curPercent} -> {newPercent}";
                return true;
            }
            catch (Exception ex)
            {
                message = $"Volume exception {ex.Message}";
                return false;
            }
        }
    }
}
