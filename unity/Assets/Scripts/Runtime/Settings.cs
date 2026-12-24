using UnityEngine;

namespace CarretaJoy
{
    /// <summary>Ajustes do jogador, guardados no aparelho.</summary>
    public static class Settings
    {
        public static float Music = 0.7f;
        public static int Quality = 1;        // 0 leve, 1 médio, 2 alto
        public static int Fps = 60;
        public static int CamMode = 0;        // 0 TPS (ombro), 1 normal, 2 perto, 3 longe, 4 aérea
        public static int CrewMode = 0;       // 0 acompanham a carreta na rua, 1 me seguem, 2 ficam parados
        public static bool CrewFollows => CrewMode == 1;
        public static float Sensitivity = 1f;
        public static int StartStop = 0;
        public static int StartChar = 0;
        public static int Truck = 0;          // variação da carreta (Truck.Variants)
        public static int TruckSpeed = 0;
        public static bool SafeDrive = true;  // modo seguro ao dirigir a carreta (limita velocidade ~15 km/h)
        public static bool StartDriving;      // false = controlar personagens, true = controlar a carreta
        public static readonly string[] TruckSpeedNames = { "Devagar", "Normal", "Rápida" };
        public static float TruckSpeedValue => TruckSpeed == 0 ? 3.2f : TruckSpeed == 1 ? 5.5f : 9f;

        public static readonly string[] QualityNames = { "Leve", "Médio", "Alto" };
        public static readonly string[] CamNames = { "TPS", "Normal", "Perto", "Longe", "Aérea" };
        public static readonly string[] CrewNames = { "Com a carreta", "Me seguem", "Parados" };

        public static void Load()
        {
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat("music", 0.7f));
            Quality = Mathf.Clamp(PlayerPrefs.GetInt("quality", Application.isMobilePlatform ? 1 : 2), 0, QualityNames.Length - 1);
            Fps = PlayerPrefs.GetInt("fps", 60) == 30 ? 30 : 60;
            CamMode = Mathf.Clamp(PlayerPrefs.GetInt("cam2", 0), 0, 4);
            CrewMode = Mathf.Clamp(PlayerPrefs.GetInt("crew", 0), 0, 2);
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("sens", 1f), 0.4f, 2f);
            StartStop = Mathf.Max(0, PlayerPrefs.GetInt("startStop", 0));
            StartChar = Mathf.Max(0, PlayerPrefs.GetInt("startChar", 0));
            Truck = Mathf.Max(0, PlayerPrefs.GetInt("truck", 0));
            TruckSpeed = Mathf.Clamp(PlayerPrefs.GetInt("truckSpeed", 0), 0, 2);
            SafeDrive = PlayerPrefs.GetInt("safeDrive", 1) == 1;
            StartDriving = PlayerPrefs.GetInt("startDrive", 0) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("music", Music); PlayerPrefs.SetInt("quality", Quality); PlayerPrefs.SetInt("fps", Fps);
            PlayerPrefs.SetInt("cam2", CamMode); PlayerPrefs.SetInt("crew", CrewMode); PlayerPrefs.SetFloat("sens", Sensitivity);
            PlayerPrefs.SetInt("startStop", StartStop); PlayerPrefs.SetInt("startChar", StartChar);
            PlayerPrefs.SetInt("truck", Truck); PlayerPrefs.SetInt("truckSpeed", TruckSpeed); PlayerPrefs.SetInt("safeDrive", SafeDrive ? 1 : 0);
            PlayerPrefs.SetInt("startDrive", StartDriving ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
