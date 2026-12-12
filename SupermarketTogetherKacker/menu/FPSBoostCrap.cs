using UnityEngine;
using UnityEngine.Rendering;

namespace SupermarketTogetherKacker.menu
{
    public class FPSBoostCrap
    {
        private static int originalQualityLevel = -1;
        private static ShadowQuality originalShadows = ShadowQuality.All;
        private static int originalAntiAliasing = 2;
        private static float originalShadowDistance = 50f;
        private static float originalLodBias = 1f;
        private static AnisotropicFiltering originalAniso = AnisotropicFiltering.Enable;

        public static bool fpsBoost;

        public static void FPSBoost()
        {
            if (!fpsBoost)
            {
                // Save original settings
                originalQualityLevel = QualitySettings.GetQualityLevel();
                originalShadows = QualitySettings.shadows;
                originalAntiAliasing = QualitySettings.antiAliasing;
                originalShadowDistance = QualitySettings.shadowDistance;
                originalLodBias = QualitySettings.lodBias;
                originalAniso = QualitySettings.anisotropicFiltering;

                // Crisp high-FPS settings (keeps UI & text sharp)
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.shadowDistance = 0f;
                QualitySettings.globalTextureMipmapLimit = 1;
                QualitySettings.antiAliasing = 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.realtimeReflectionProbes = false;
                QualitySettings.softParticles = false;
                QualitySettings.lodBias = 0.6f;
                QualitySettings.particleRaycastBudget = 16;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                ScalableBufferManager.ResizeBuffers(1f, 1f);

                foreach (Volume vol in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                {
                    if (vol != null) vol.enabled = false;
                }
            }
            else
            {
                if (originalQualityLevel >= 0) QualitySettings.SetQualityLevel(originalQualityLevel, true);
                QualitySettings.shadows = originalShadows != ShadowQuality.Disable ? originalShadows : ShadowQuality.All;
                QualitySettings.shadowDistance = originalShadowDistance > 0f ? originalShadowDistance : 50f;
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.antiAliasing = originalAntiAliasing > 0 ? originalAntiAliasing : 2;
                QualitySettings.anisotropicFiltering = originalAniso;
                QualitySettings.realtimeReflectionProbes = true;
                QualitySettings.softParticles = true;
                QualitySettings.lodBias = originalLodBias > 0f ? originalLodBias : 1f;
                QualitySettings.particleRaycastBudget = 256;
                ScalableBufferManager.ResizeBuffers(1f, 1f);

                foreach (Volume vol in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                {
                    if (vol != null) vol.enabled = true;
                }
            }
        }
    }
}
