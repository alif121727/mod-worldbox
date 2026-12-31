using System;
using System.Reflection;

namespace DivineGodMod
{
    /// <summary>Features 26-32: audio is completely optional. When no audio
    /// type is exposed, every call logs a stable fallback message.</summary>
    public static class DivineAudioManager
    {
        private static Type _audioType;
        private static bool _resolved;

        public static void Initialize()
        {
            _audioType = FindAudioType();
            _resolved = true;
            Main.LogInfo(_audioType != null
                ? "Feature 26 (Attack Sound): audio API found"
                : "Feature 26 (Attack Sound): audio API not found, fallback to log");
        }

        public static void Attack(string affinity)
        {
            Play("attack_" + affinity);
        }

        public static void Summon(string rank)
        {
            Play("summon_" + rank);
        }

        public static void Death(string rank)
        {
            Play("death_" + rank);
        }

        public static void UiClick(string tab)
        {
            Play("ui_" + tab);
        }

        public static void Victory(string rank)
        {
            Play("victory_" + rank);
        }

        private static void Play(string key)
        {
            if (!_resolved) Initialize();
            try
            {
                if (_audioType == null)
                {
                    Main.LogInfo("Audio fallback: " + key);
                    return;
                }
                MethodInfo play = _audioType.GetMethod("Play", BindingFlags.Public | BindingFlags.Static);
                if (play == null)
                {
                    Main.LogInfo("Audio fallback (no Play): " + key);
                    return;
                }
                ParameterInfo[] parameters = play.GetParameters();
                if (parameters.Length == 1) play.Invoke(null, new object[] { key });
                else Main.LogInfo("Audio fallback (signature): " + key);
            }
            catch (Exception e)
            {
                Main.LogWarning("Audio fallback for " + key + ": " + e.Message);
            }
        }

        private static Type FindAudioType()
        {
            string[] names = { "AudioManager", "SoundPlayer", "Sakuga.AudioManager" };
            for (int i = 0; i < names.Length; i++)
            {
                Type type = Type.GetType(names[i]);
                if (type != null) return type;
            }
            return null;
        }
    }
}
