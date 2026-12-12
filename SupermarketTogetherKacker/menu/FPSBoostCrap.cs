using UnityEngine;

namespace SupermarketTogetherKacker.menu
{
    public class FPSBoostCrap
    {
        private static int originalQualityLevel;
        private static ShadowQuality originalShadows;
        private static int originalTextureMipmapLimit;
        private static int originalAntiAliasing;
        private static float originalShadowDistance;
        private static bool originalRealtimeReflections;
        private static bool originalSoftParticles;
        private static float originalRenderScaleX;
        private static float originalRenderScaleY;

        public static bool fpsBoost; 
        
        public static void FPSBoost()
        {
            if (!fpsBoost)
            {
                // Save Original
                originalQualityLevel = QualitySettings.GetQualityLevel();
                originalShadows = QualitySettings.shadows;
                originalTextureMipmapLimit = QualitySettings.globalTextureMipmapLimit;
                originalAntiAliasing = QualitySettings.antiAliasing;
                originalShadowDistance = QualitySettings.shadowDistance;
                originalRealtimeReflections = QualitySettings.realtimeReflectionProbes;
                originalSoftParticles = QualitySettings.softParticles;
                originalRenderScaleX = ScalableBufferManager.widthScaleFactor;
                originalRenderScaleY = ScalableBufferManager.heightScaleFactor;
                
                // Set Settings
                QualitySettings.SetQualityLevel(0, true);
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.globalTextureMipmapLimit = 2;
                QualitySettings.antiAliasing = 0;
                QualitySettings.realtimeReflectionProbes = false;
                QualitySettings.softParticles = false;
                QualitySettings.shadowDistance = 0f;
                ScalableBufferManager.ResizeBuffers(0.75f, 0.75f);
            }
            else
            {
                int targetQuality = originalQualityLevel > 0 ? originalQualityLevel : Mathf.Max(0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(targetQuality, true);
                QualitySettings.shadows = originalShadows != ShadowQuality.Disable ? originalShadows : ShadowQuality.All;
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.antiAliasing = originalAntiAliasing > 0 ? originalAntiAliasing : 2;
                QualitySettings.shadowDistance = originalShadowDistance > 0f ? originalShadowDistance : 50f;
                QualitySettings.realtimeReflectionProbes = true;
                QualitySettings.softParticles = true;
                ScalableBufferManager.ResizeBuffers(1f, 1f);
            }
        }
    }
}