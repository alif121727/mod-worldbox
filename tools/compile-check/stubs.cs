// Offline compile-check stubs. These mirror only the members the mod calls.
// They are NOT shipped with the mod and are never compiled by NeoModLoader.
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
    }

    public class Component : Object
    {
        public Transform transform;
        public GameObject gameObject;
    }

    public class Behaviour : Component
    {
    }

    public class MonoBehaviour : Behaviour
    {
    }

    public class GameObject : Object
    {
        public Transform transform;
        public void SetActive(bool pValue)
        {
        }
    }

    public class Transform : Component
    {
        public void SetParent(Transform pParent)
        {
        }

        public void SetSiblingIndex(int pIndex)
        {
        }
    }

    public class Sprite : Object
    {
    }

    public struct Vector2
    {
        public float x;
        public float y;

        public Vector2(float pX, float pY)
        {
            x = pX;
            y = pY;
        }
    }

    public struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float pX, float pY, float pZ)
        {
            x = pX;
            y = pY;
            z = pZ;
        }
    }

    public struct Vector2Int
    {
        public int x;
        public int y;

        public Vector2Int(int pX, int pY)
        {
            x = pX;
            y = pY;
        }
    }

    public static class Resources
    {
        public static T Load<T>(string pPath) where T : Object
        {
            return null;
        }
    }

    public static class Debug
    {
        public static void Log(object pMessage)
        {
        }

        public static void LogWarning(object pMessage)
        {
        }

        public static void LogError(object pMessage)
        {
        }
    }
}

namespace NeoModLoader.api
{
    public abstract class BasicMod<T> : UnityEngine.MonoBehaviour where T : BasicMod<T>
    {
        protected abstract void OnModLoad();

        public static void LogInfo(string pMessage)
        {
        }

        public static void LogWarning(string pMessage)
        {
        }

        public static void LogError(string pMessage)
        {
        }
    }
}

namespace NeoModLoader.General
{
    public static class PowerTabNames
    {
        public const string Other = "other";
    }

    public static class PowerButtonCreator
    {
        public static PowerButton CreateGodPowerButton(string pGodPowerId, UnityEngine.Sprite pIcon,
            UnityEngine.Transform pParent = null, UnityEngine.Vector2 pLocalPosition = default(UnityEngine.Vector2))
        {
            return null;
        }

        public static PowersTab GetTab(string pId)
        {
            return null;
        }

        public static void AddButtonToTab(PowerButton pButton, PowersTab pTab, int? pSiblingIndex = null)
        {
        }
    }
}

namespace NeoModLoader.General.UI.Tab
{
    public static class TabManager
    {
        public static PowersTab CreateTab(string pName, string pTitleKey, string pDescKey, UnityEngine.Sprite pIcon,
            string pOptionDescKey = "hotkey_tip_tab_other")
        {
            return null;
        }
    }

    public static class PowersTabExtension
    {
        public static void AddPowerButton(this PowersTab pTab, string pGroupId, PowerButton pPowerButton)
        {
        }

        public static void UpdateLayout(this PowersTab pTab)
        {
        }
    }
}

public class Asset
{
    public string id;
}

public class BaseStats
{
    public float this[string pId]
    {
        get { return 0f; }
        set { }
    }
}

public enum TraitType
{
    Positive,
    Negative,
    Other
}

public delegate bool WorldAction(BaseSimObject pTarget = null, WorldTile pTile = null);

public delegate bool PowerActionWithID(WorldTile pTile, string pPowerId);

public class ActorTrait : Asset
{
    public string path_icon;
    public string group_id;
    public TraitType type;
    public BaseStats base_stats;
    public WorldAction action_special_effect;
    public float special_effect_interval;
    public bool is_mutation_box_allowed;
    public int rate_birth;
    public int rate_acquire_grow_up;
    public int rate_inherit;
    public bool can_be_given;
}

public class GodPower : Asset
{
    public string name;
    public string path_icon;
    public PowerActionWithID click_special_action;
}

public class AssetLibrary<T>
{
    public T add(T pAsset)
    {
        return pAsset;
    }

    public T get(string pId)
    {
        return default(T);
    }
}

public class ActorTraitLibrary : AssetLibrary<ActorTrait>
{
}

public class PowerLibrary : AssetLibrary<GodPower>
{
}

public static class AssetManager
{
    public static ActorTraitLibrary traits;
    public static PowerLibrary powers;
}

public class TileType
{
    public bool ground;
}

public class WorldTile
{
    public UnityEngine.Vector2Int pos;
    public TileType Type;

    public void setTileType(string pType)
    {
    }
}

public static class World
{
    public static MapBox world;
}

public class MapBox
{
    public ActorManager units;

    public WorldTile GetTile(int pX, int pY)
    {
        return null;
    }

    public static void spawnLightningSmall(WorldTile pTile, float pScale = 0.25f, Actor pActor = null)
    {
    }
}

public class ActorManager
{
    public Actor spawnNewUnit(string pSpeciesId, WorldTile pTile, bool pSpawnSound = false,
        bool pMiracleSpawn = false, float pSpawnHeight = 6f, object pSubspecies = null,
        bool pGiveOwnerlessItems = false, bool pAdultAge = false)
    {
        return null;
    }
}

public class BaseSimObject : UnityEngine.Object
{
    public Actor a;
    public WorldTile current_tile;

    public bool isAlive()
    {
        return true;
    }
}

public class Actor : BaseSimObject
{
    public long id;

    public bool addTrait(string pTraitId, bool pRemoveOpposites = false)
    {
        return true;
    }

    public bool hasTrait(string pTraitId)
    {
        return false;
    }

    public void setName(string pName, bool pTrack = true)
    {
    }
}

public static class ActionLibrary
{
    public static bool healingAuraEffect(BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool sunblessedEffect(BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool regenerationEffect(BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool megaHeartbeat(BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool tryToGrowTree(BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool teleportRandom(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool castLightning(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool castSpawnSkeleton(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }

    public static bool castSpawnFertilizer(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null)
    {
        return true;
    }
}

public static class Finder
{
    public static IEnumerable<Actor> getUnitsFromChunk(WorldTile pTile, int pChunkRadius, float pTileRadius = 0f,
        bool pRandom = false)
    {
        yield break;
    }
}

public static class Randy
{
    public static bool randomChance(float pChance)
    {
        return true;
    }
}

public static class SpriteTextureLoader
{
    public static UnityEngine.Sprite getSprite(string pPath)
    {
        return null;
    }
}

public class PowersTab : UnityEngine.MonoBehaviour
{
}

public class PowerButton : UnityEngine.MonoBehaviour
{
}
