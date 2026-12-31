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
        public GameObject()
        {
        }
        public GameObject(string pName)
        {
        }
        public GameObject(string pName, params System.Type[] pComponents)
        {
        }
        public T GetComponent<T>() where T : Component { return null; }
        public T AddComponent<T>() where T : Component { return null; }
        public void SetActive(bool pValue)
        {
        }
    }

    public class Transform : Component
    {
        public void SetParent(Transform pParent)
        {
        }
        public void SetParent(Transform pParent, bool pWorldPositionStays)
        {
        }

        public void SetSiblingIndex(int pIndex)
        {
        }
    }

    public class Sprite : Object
    {
        public static Sprite Create(Texture2D pTexture, Rect pRect, Vector2 pPivot)
        {
            return null;
        }
    }

    public struct Rect
    {
        public float x;
        public float y;
        public float width;
        public float height;

        public Rect(float pX, float pY, float pWidth, float pHeight)
        {
            x = pX;
            y = pY;
            width = pWidth;
            height = pHeight;
        }
    }

    public struct Color32
    {
        public byte r;
        public byte g;
        public byte b;
        public byte a;

        public Color32(byte pR, byte pG, byte pB, byte pA)
        {
            r = pR;
            g = pG;
            b = pB;
            a = pA;
        }
    }

    public enum TextureFormat
    {
        RGBA32
    }

    public class Texture2D : Object
    {
        public Texture2D(int pWidth, int pHeight, TextureFormat pFormat, bool pMipChain)
        {
        }

        public void SetPixels32(Color32[] pColors)
        {
        }

        public void Apply()
        {
        }
    }

    public struct Vector2
    {
        public static Vector2 zero = new Vector2(0f, 0f);
        public float x;
        public float y;

        public Vector2(float pX, float pY)
        {
            x = pX;
            y = pY;
        }

        public float sqrMagnitude
        {
            get { return x * x + y * y; }
        }

        public static Vector2 operator -(Vector2 pA, Vector2 pB)
        {
            return new Vector2(pA.x - pB.x, pA.y - pB.y);
        }

        public static float Distance(Vector2 pA, Vector2 pB)
        {
            return (pA - pB).sqrMagnitude;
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
        public static T GetBuiltinResource<T>(string pPath) where T : Object
        {
            return null;
        }
    }

    public class Font : Object
    {
    }

    public class CanvasRenderer : Component
    {
    }

    public class RectTransform : Transform
    {
        public Vector2 sizeDelta;
        public Vector2 localPosition;
        public Vector2 pivot;
    }

    public struct Color
    {
        public float r;
        public float g;
        public float b;
        public float a;
        public Color(float pR, float pG, float pB, float pA)
        {
            r = pR;
            g = pG;
            b = pB;
            a = pA;
        }
    }

    public enum TextAnchor
    {
        MiddleCenter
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

namespace UnityEngine.UI
{
    public class Graphic : UnityEngine.Component
    {
        public UnityEngine.Color color;
        public bool raycastTarget;
    }
    public class Text : Graphic
    {
        public string text;
        public UnityEngine.Font font;
        public int fontSize;
        public UnityEngine.TextAnchor alignment;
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
        public static void SetLayout(this PowersTab pTab, System.Collections.Generic.List<string> pGroupIds)
        {
        }
        public static void AddPowerButton(this PowersTab pTab, string pGroupId, PowerButton pPowerButton)
        {
        }
        public static void PutElement(this PowersTab pTab, string pGroupId, UnityEngine.RectTransform pObjRect,
            UnityEngine.Vector2 pPositionInGroup, bool pPlacehold = true)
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

public delegate bool AttackAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null);

public class ActorTrait : Asset
{
    public string path_icon;
    public string group_id;
    public TraitType type;
    public BaseStats base_stats;
    public WorldAction action_special_effect;
    public AttackAction action_attack_target;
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
    public List<T> list = new List<T>();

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

public class ActorAsset : Asset
{
    public string race;
    public string name_locale;
    public List<string> traits = new List<string>();
}

public class ActorAssetLibrary : AssetLibrary<ActorAsset>
{
    public ActorAsset clone(string pNew, string pFrom)
    {
        return new ActorAsset { id = pNew };
    }
}

public static class AssetManager
{
    public static ActorTraitLibrary traits;
    public static PowerLibrary powers;
    public static ActorAssetLibrary actor_library;
}

public class TileType
{
    public bool ground;
    public bool liquid;
    public bool grass;
    public bool rocks;
    public bool mountains;
}

public class City : Asset
{
    public Kingdom kingdom;
    public bool isAlive() { return true; }
    public void joinAnotherKingdom(Kingdom pKingdom, bool pCaptured = false, bool pRebellion = false) { }
    public void newCityEvent(Actor pActor) { }
    public void setUnitMetas(Actor pActor) { }
}

public class CityManager
{
    public City newCity(Kingdom pKingdom, TileZone pZone, Actor pOriginalActor) { return null; }
}

public class TileZone
{
    public City city;
}

public class WorldTile
{
    public UnityEngine.Vector2Int pos;
    public int x;
    public int y;
    public TileType Type;
    public TileZone zone;

    public void setTileType(string pType)
    {
    }
}

public class KingdomData
{
    public string name;
}

public class Kingdom : Asset
{
    public KingdomData data = new KingdomData();
    public bool wild;
    public City capital;
    public bool isAlive() { return true; }
    public bool isCiv() { return true; }
    public bool isNeutral() { return false; }
    public void setName(string pName, bool pTrack = true) { }
    public void setKing(Actor pActor, bool pFromLoad = false) { }
    public void setCapital(City pCity) { }
    public void setUnitMetas(Actor pActor) { }
    public System.Collections.Generic.IEnumerable<War> getWars(bool pRandom = false) { yield break; }
}

public class War
{
    public bool isMainAttacker(Kingdom pKingdom) { return false; }
    public bool isMainDefender(Kingdom pKingdom) { return false; }
}

public class KingdomManager
{
    public Kingdom makeNewCivKingdom(Actor pActor, string pID = null, bool pLog = true)
    {
        return null;
    }
}

public class ProjectileManager
{
    public Projectile spawn(BaseSimObject pInitiator, BaseSimObject pTargetObject, string pAssetID,
        UnityEngine.Vector3 pLaunchPosition, UnityEngine.Vector3 pTargetPosition, float pTargetZ = 0f,
        float pStartPosZ = 0.25f)
    {
        return null;
    }
}

public class Projectile
{
}

public class BaseEffect : UnityEngine.Object
{
}

public static class EffectsLibrary
{
    public static BaseEffect spawnAtTile(string pID, WorldTile pTile, float pScale)
    {
        return null;
    }
}

public static class World
{
    public static MapBox world;
}

public class MapBox
{
    public ActorManager units;
    public ProjectileManager projectiles = new ProjectileManager();
    public KingdomManager kingdoms = new KingdomManager();
    public CityManager cities = new CityManager();
    public DiplomacyManager diplomacy = new DiplomacyManager();

    public WorldTile GetTile(int pX, int pY)
    {
        return null;
    }

    public double getCurWorldTime()
    {
        return 0.0;
    }

    public static void spawnLightningBig(WorldTile pTile, float pScale = 0.25f, Actor pActor = null)
    {
    }

    public static void spawnLightningSmall(WorldTile pTile, float pScale = 0.25f, Actor pActor = null)
    {
    }

    public void applyForceOnTile(WorldTile pTile, int pRad = 10, float pForceAmount = 1.5f, bool pForceOut = true,
        int pDamage = 0, string[] pIgnoreKingdoms = null, BaseSimObject pByWho = null)
    {
    }
}

public class ActorManager : System.Collections.IEnumerable
{
    public System.Collections.IEnumerator GetEnumerator()
    {
        yield break;
    }

    public Actor spawnNewUnit(string pSpeciesId, WorldTile pTile, bool pSpawnSound = false,
        bool pMiracleSpawn = false, float pSpawnHeight = 6f, object pSubspecies = null,
        bool pGiveOwnerlessItems = false, bool pAdultAge = false)
    {
        return null;
    }
}

public enum AttackType
{
    None,
    Other
}

public class DiplomacyManager
{
    internal War startWar(Kingdom pAttacker, Kingdom pDefender, WarTypeAsset pAsset, bool pLog = true) { return null; }
}

public class WarTypeAsset { }
public static class WarTypeLibrary
{
    public static WarTypeAsset normal = new WarTypeAsset();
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
    public void setActorScale(float pValue)
    {
    }
    public long id;
    public UnityEngine.Vector2 current_position;
    public ActorAsset asset;
    public Kingdom kingdom;
    public City city;

    public bool addTrait(string pTraitId, bool pRemoveOpposites = false)
    {
        return true;
    }

    public bool hasTrait(string pTraitId)
    {
        return false;
    }

    public int getHealth()
    {
        return 1;
    }

    public int getMaxHealth()
    {
        return 1;
    }

    public bool hasHealth()
    {
        return true;
    }

    public string getName()
    {
        return "actor";
    }

    public void removeTrait(string pTraitId)
    {
    }

    public void setAsset(ActorAsset pAsset)
    {
    }

    public void joinKingdom(Kingdom pKingdom) { }
    public void joinCity(City pCity) { }
    public void createDefaultCultureAndLanguageAndClan(string pCultureName = null) { }
    public void dieAndDestroy(AttackType pType)
    {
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

    public static bool tryToGrowTree(BaseSimObject pTarget, WorldTile pTile = null)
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

    public static int randomInt(int pMinInclusive, int pMaxExclusive)
    {
        return pMinInclusive;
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
    public string name;
}

public class PowerButton : UnityEngine.MonoBehaviour
{
}
