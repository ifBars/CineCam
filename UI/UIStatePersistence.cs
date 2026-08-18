using MelonLoader.Utils;
using System;
using System.IO;

namespace CineCam.UI
{
    public static class UIStatePersistence
    {
        private static readonly string SavePath = Path.Combine(
            MelonEnvironment.UserDataDirectory,
            "CineCam",
            "ui_state.json");

        private static readonly string PanelStatePath = Path.Combine(
            MelonEnvironment.UserDataDirectory,
            "CineCam",
            "panel_states.json");

        public static void Save(UIState state, MelonLoader.MelonLogger.Instance loggerInstance)
        {
            try
            {
                string directory = Path.GetDirectoryName(SavePath);
                if (!Directory.Exists(directory) && !string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string jsonData = $"{{\"IsUIVisible\":{state.IsUIVisible.ToString().ToLower()},\"PanelStates\":{state.SerializePanelStates()}}}";
                File.WriteAllText(SavePath, jsonData);

                string panelJsonData = state.SerializePanelStates();
                File.WriteAllText(PanelStatePath, panelJsonData);
            }
            catch (Exception ex)
            {
                loggerInstance.Error($"Failed to save UI state: {ex.Message}\nStack trace: {ex.StackTrace}");
            }
        }

        public static UIState Load(MelonLoader.MelonLogger.Instance loggerInstance)
        {
            try
            {
                if (!File.Exists(SavePath))
                {
                    return new UIState { IsUIVisible = false };
                }

                string jsonData = File.ReadAllText(SavePath);
                UIState state = new UIState();

                try
                {
                    int visibleStart = jsonData.IndexOf("\"IsUIVisible\":") + "\"IsUIVisible\":".Length;
                    int visibleEnd = jsonData.IndexOf(",", visibleStart);
                    string visibleStr = jsonData.Substring(visibleStart, visibleEnd - visibleStart).Trim();
                    state.IsUIVisible = visibleStr.ToLower() == "true";

                    if (File.Exists(PanelStatePath))
                    {
                        string panelJsonData = File.ReadAllText(PanelStatePath);
                        state.DeserializePanelStates(panelJsonData);
                    }
                }
                catch (Exception ex)
                {
                    loggerInstance.Error($"Error parsing main UI state: {ex.Message}");
                    state.IsUIVisible = false;
                }

                return state;
            }
            catch (Exception ex)
            {
                loggerInstance.Error($"Failed to load UI state: {ex.Message}\nStack trace: {ex.StackTrace}");
                return new UIState { IsUIVisible = false };
            }
        }
    }
}
