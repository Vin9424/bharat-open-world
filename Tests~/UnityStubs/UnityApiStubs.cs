// Minimal Unity 2022.3 LTS + URP + uGUI + UnityEditor API surface stubs strictly for headless C# syntax/type verification.
// Lives in Tests~/ so Unity completely ignores this file.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public enum LightType { Spot, Directional, Point, Area }
    public enum LightShadows { None, Hard, Soft }
    public enum FogMode { Linear, Exponential, ExponentialSquared }
    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }
    public enum TextureFormat { RGBA32, RGB24 }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum RigidbodyInterpolation { None, Interpolate, Extrapolate }
    public enum CollisionDetectionMode { Discrete, Continuous, ContinuousDynamic }
    public enum KeyCode { Space, LeftShift, E, F, H, L, Escape }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public enum UIOrientation { LandscapeLeft }

    public static class SleepTimeout { public const int NeverSleep = -1; }
    public enum RuntimeAnimatorControllerDummy { }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public static Vector2 ClampMagnitude(Vector2 v, float max) => v.magnitude > max ? v * (max / v.magnitude) : v;
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 v, float s) => new Vector2(v.x * s, v.y * s);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? new Vector3(x / m, y / m, z / m) : zero; } }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator /(Vector3 a, float s) => new Vector3(a.x / s, a.y / s, a.z / s);
    }

    public struct Quaternion
    {
        public static Quaternion identity => new Quaternion();
        public static Quaternion Euler(float x, float y, float z) => new Quaternion();
        public static Quaternion LookRotation(Vector3 f, Vector3 u) => new Quaternion();
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion();
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public float maxColorComponent => Mathf.Max(r, Mathf.Max(g, b));
        public static Color white => new Color(1, 1, 1, 1);
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color operator *(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a);
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public const float Deg2Rad = PI / 180f;
        public static float Abs(float v) => Math.Abs(v);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float c, float t, float d) => t;
        public static float Sin(float r) => (float)Math.Sin(r);
        public static float Cos(float r) => (float)Math.Cos(r);
        public static float Exp(float x) => (float)Math.Exp(x);
        public static float Pow(float x, float y) => (float)Math.Pow(x, y);
        public static float Floor(float x) => (float)Math.Floor(x);
        public static int FloorToInt(float x) => (int)Math.Floor(x);
        public static int CeilToInt(float x) => (int)Math.Ceiling(x);
        public static int RoundToInt(float x) => (int)Math.Round(x);
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < 1e-5f;
        public static float PerlinNoise(float x, float y) => 0.5f;
    }

    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object obj) { }
        public static void DestroyImmediate(Object obj) { }
        public static T Instantiate<T>(T original, Transform parent) where T : Object => original;
        public static T FindObjectOfType<T>() where T : Object => null;
    }

    public class Component : Object
    {
        public GameObject gameObject { get; } = new GameObject();
        public Transform transform { get; } = new Transform();
        public T GetComponent<T>() where T : class => null;
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : class => Array.Empty<T>();
    }

    public class Behaviour : Component { public bool enabled { get; set; } = true; }
    public class MonoBehaviour : Behaviour { }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }

    public class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { this.name = name; }
        public Transform transform { get; } = new Transform();
        public int layer { get; set; }
        public string tag { get; set; }
        public bool isStatic { get; set; }
        public bool activeSelf => true;
        public void SetActive(bool value) { }
        public T AddComponent<T>() where T : Component, new() => new T();
        public T GetComponent<T>() where T : class => null;
        public T GetComponentInChildren<T>() where T : class => null;
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : class => Array.Empty<T>();
        public static GameObject Find(string name) => null;
        public static GameObject CreatePrimitive(PrimitiveType type) => new GameObject(type.ToString());
    }

    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Vector3 forward { get; set; }
        public Vector3 up { get; set; }
        public void SetParent(Transform parent, bool worldPositionStays = true) { }
        public void SetPositionAndRotation(Vector3 pos, Quaternion rot) { position = pos; rotation = rot; }
        public void LookAt(Vector3 target) { }
        public Vector3 TransformPoint(Vector3 p) => p;
        public Vector3 InverseTransformPoint(Vector3 p) => p;
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Vector2 pivot { get; set; }
    }

    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            return true;
        }
    }

    public class Camera : Behaviour
    {
        public static Camera main => null;
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public float fieldOfView { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
    }

    public class Light : Behaviour
    {
        public LightType type { get; set; }
        public LightShadows shadows { get; set; }
        public float shadowStrength { get; set; }
        public float shadowBias { get; set; }
        public float shadowNormalBias { get; set; }
        public float intensity { get; set; }
        public float range { get; set; }
        public float spotAngle { get; set; }
        public Color color { get; set; }
    }

    public class AudioListener : Behaviour { public static float volume { get; set; } }
    public class AudioClip : Object
    {
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) => new AudioClip { name = name };
        public bool SetData(float[] data, int offsetSamples) => true;
    }
    public class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public bool loop { get; set; }
        public bool playOnAwake { get; set; }
        public float spatialBlend { get; set; }
        public float volume { get; set; }
        public float pitch { get; set; }
        public bool isPlaying => false;
        public void Play() { }
        public void Stop() { }
        public void PlayOneShot(AudioClip clip, float volumeScale = 1f) { }
    }

    public class Collider : Component { public bool enabled { get; set; } }
    public class BoxCollider : Collider { public Vector3 center { get; set; } public Vector3 size { get; set; } }
    public class MeshCollider : Collider { public Mesh sharedMesh { get; set; } }
    public class CharacterController : Collider
    {
        public float height { get; set; }
        public float radius { get; set; }
        public Vector3 center { get; set; }
        public float stepOffset { get; set; }
        public float slopeLimit { get; set; }
        public float skinWidth { get; set; }
        public bool isGrounded => true;
        public void Move(Vector3 motion) { }
    }

    public struct JointSpring { public float spring, damper, targetPosition; }
    public struct WheelFrictionCurve { public float extremumSlip, extremumValue, asymptoteSlip, asymptoteValue, stiffness; }
    public struct WheelHit { public Vector3 point; }

    public class WheelCollider : Collider
    {
        public float mass { get; set; }
        public float radius { get; set; }
        public float suspensionDistance { get; set; }
        public float forceAppPointDistance { get; set; }
        public float steerAngle { get; set; }
        public float motorTorque { get; set; }
        public float brakeTorque { get; set; }
        public JointSpring suspensionSpring { get; set; }
        public WheelFrictionCurve forwardFriction { get; set; }
        public WheelFrictionCurve sidewaysFriction { get; set; }
        public bool GetGroundHit(out WheelHit hit) { hit = default; return true; }
        public void GetWorldPose(out Vector3 pos, out Quaternion quat) { pos = Vector3.zero; quat = Quaternion.identity; }
    }

    public class Rigidbody : Component
    {
        public float mass { get; set; }
        public float drag { get; set; }
        public float angularDrag { get; set; }
        public Vector3 centerOfMass { get; set; }
        public Vector3 position { get; set; }
        public Vector3 velocity { get; set; }
        public Vector3 angularVelocity { get; set; }
        public RigidbodyInterpolation interpolation { get; set; }
        public CollisionDetectionMode collisionDetectionMode { get; set; }
        public void AddForceAtPosition(Vector3 force, Vector3 pos) { }
    }

    public class Collision { public Vector3 relativeVelocity { get; } }
    public struct RaycastHit { public float distance; }

    public static class Physics
    {
        public static bool SphereCast(Vector3 origin, float radius, Vector3 direction, out RaycastHit hit, float maxDistance, int layerMask, QueryTriggerInteraction q) { hit = default; return false; }
        public static bool CheckCapsule(Vector3 start, Vector3 end, float radius, int layerMask, QueryTriggerInteraction q) => false;
    }

    public class Mesh : Object
    {
        public Vector3[] vertices { get; set; }
        public Vector2[] uv { get; set; }
        public Color[] colors { get; set; }
        public int[] triangles { get; set; }
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
    }

    public class MeshFilter : Component { public Mesh sharedMesh { get; set; } }
    public class MaterialPropertyBlock
    {
        public void SetColor(string name, Color val) { }
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; }
        public Material sharedMaterial { get; set; }
        public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public void GetPropertyBlock(MaterialPropertyBlock mpb) { }
        public void SetPropertyBlock(MaterialPropertyBlock mpb) { }
    }
    public class MeshRenderer : Renderer { }

    public class Shader : Object { public static Shader Find(string name) => new Shader(); }
    public class Texture : Object { public TextureWrapMode wrapMode { get; set; } public FilterMode filterMode { get; set; } }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat fmt, bool mipChain, bool linear = false) { }
        public void SetPixels(Color[] colors) { }
        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false) { }
    }
    public class Material : Object
    {
        public Material(Shader s) { }
        public bool enableInstancing { get; set; }
        public int renderQueue { get; set; }
        public bool HasProperty(string n) => true;
        public void SetColor(string n, Color c) { }
        public void SetFloat(string n, float f) { }
        public void SetInt(string n, int i) { }
        public void SetTexture(string n, Texture t) { }
        public void SetTextureScale(string n, Vector2 v) { }
        public void EnableKeyword(string k) { }
    }

    public struct LOD { public LOD(float screenRelativeTransitionHeight, Renderer[] renderers) { } }
    public class LODGroup : Component
    {
        public void SetLODs(LOD[] lods) { }
        public void RecalculateBounds() { }
    }

    public class RuntimeAnimatorController : Object { }
    public class Animator : Behaviour
    {
        public RuntimeAnimatorController runtimeAnimatorController { get; set; }
        public static int StringToHash(string s) => s.GetHashCode();
        public void SetFloat(int id, float v) { }
        public void SetFloat(int id, float v, float dampTime, float deltaTime) { }
        public void SetBool(int id, bool v) { }
    }

    public class Font : Object { }
    public class Canvas : Behaviour { public RenderMode renderMode { get; set; } public int sortingOrder { get; set; } }

    public static class Resources
    {
        public static T GetBuiltinResource<T>(string path) where T : Object => null;
    }

    public static class RenderSettings
    {
        public static bool fog { get; set; }
        public static FogMode fogMode { get; set; }
        public static Color fogColor { get; set; }
        public static float fogDensity { get; set; }
        public static UnityEngine.Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientLight { get; set; }
    }

    public static class QualitySettings
    {
        public static int vSyncCount { get; set; }
        public static float lodBias { get; set; }
        public static int globalTextureMipmapLimit { get; set; }
        public static float shadowDistance { get; set; }
        public static int pixelLightCount { get; set; }
        public static UnityEngine.Rendering.RenderPipelineAsset renderPipeline { get; set; }
    }

    public static class Application
    {
        public static string persistentDataPath => "/tmp";
        public static int targetFrameRate { get; set; }
        public static bool runInBackground { get; set; }
    }

    public static class Screen
    {
        public static int sleepTimeout { get; set; }
        public static float dpi => 320f;
    }

    public static class Time
    {
        public static float deltaTime => 0.016f;
        public static float unscaledDeltaTime => 0.016f;
        public static float fixedDeltaTime => 0.02f;
        public static float time => 1f;
        public static float unscaledTime => 1f;
        public static float timeScale { get; set; } = 1f;
    }

    public static class Input
    {
        public static bool GetMouseButton(int b) => false;
        public static float GetAxis(string n) => 0f;
        public static float GetAxisRaw(string n) => 0f;
        public static bool GetKey(KeyCode k) => false;
        public static bool GetKeyDown(KeyCode k) => false;
    }

    public static class JsonUtility
    {
        public static string ToJson(object obj, bool prettyPrint = false) => "{}";
        public static T FromJson<T>(string json) where T : new() => new T();
    }

    public static class Debug
    {
        public static void Log(object msg) { }
        public static void LogWarning(object msg) { }
        public static void LogError(object msg) { }
    }

    namespace Rendering
    {
        public enum BlendMode { SrcAlpha, OneMinusSrcAlpha }
        public enum ShadowCastingMode { Off, On }
        public enum AmbientMode { Flat }
        public enum GraphicsDeviceType { OpenGLES3, Vulkan }
        public class RenderPipelineAsset : ScriptableObject { }
        public static class GraphicsSettings
        {
            public static RenderPipelineAsset currentRenderPipeline { get; set; }
            public static RenderPipelineAsset renderPipelineAsset { get; set; }
        }

        namespace Universal
        {
            public class UniversalRendererData : ScriptableObject { }
            public class UniversalRenderPipelineAsset : RenderPipelineAsset
            {
                public float renderScale { get; set; }
                public float shadowDistance { get; set; }
                public int shadowCascadeCount { get; set; }
                public bool supportsHDR { get; set; }
                public static UniversalRenderPipelineAsset Create(UniversalRendererData data) => new UniversalRenderPipelineAsset();
            }
        }
    }

    namespace Events
    {
        public delegate void UnityAction();
        public delegate void UnityAction<T>(T arg);
        public class UnityEvent { public void AddListener(UnityAction call) { } }
        public class UnityEvent<T> { public void AddListener(UnityAction<T> call) { } }
    }

    namespace EventSystems
    {
        public interface IPointerDownHandler { void OnPointerDown(PointerEventData eventData); }
        public interface IDragHandler { void OnDrag(PointerEventData eventData); }
        public interface IPointerUpHandler { void OnPointerUp(PointerEventData eventData); }
        public interface IPointerExitHandler { void OnPointerExit(PointerEventData eventData); }
        public class PointerEventData { public int pointerId; public Vector2 position; public Camera pressEventCamera; }
        public class EventSystem : MonoBehaviour { }
        public class StandaloneInputModule : MonoBehaviour { }
    }

    namespace UI
    {
        public class Graphic : MonoBehaviour { public Color color { get; set; } public bool raycastTarget { get; set; } public RectTransform rectTransform { get; } = new RectTransform(); }
        public class Image : Graphic
        {
            public enum Type { Simple, Filled }
            public enum FillMethod { Horizontal }
            public Type type { get; set; }
            public FillMethod fillMethod { get; set; }
            public float fillAmount { get; set; }
        }
        public class RawImage : Graphic { public Texture texture { get; set; } }
        public class Text : Graphic { public Font font { get; set; } public string text { get; set; } public int fontSize { get; set; } public TextAnchor alignment { get; set; } }
        public class Button : MonoBehaviour { public Events.UnityEvent onClick { get; } = new Events.UnityEvent(); }
        public class Slider : MonoBehaviour
        {
            public float minValue { get; set; }
            public float maxValue { get; set; }
            public float value { get; set; }
            public RectTransform fillRect { get; set; }
            public RectTransform handleRect { get; set; }
            public Graphic targetGraphic { get; set; }
            public Events.UnityEvent<float> onValueChanged { get; } = new Events.UnityEvent<float>();
            public void SetValueWithoutNotify(float v) { value = v; }
        }
        public class CanvasScaler : MonoBehaviour
        {
            public enum ScaleMode { ScaleWithScreenSize }
            public ScaleMode uiScaleMode { get; set; }
            public Vector2 referenceResolution { get; set; }
            public float matchWidthOrHeight { get; set; }
            public float scaleFactor { get; set; }
        }
        public class GraphicRaycaster : MonoBehaviour { }
    }
}

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItemAttribute : Attribute { public MenuItemAttribute(string name) { } }
    public enum BuildTargetGroup { Android }
    public enum BuildTarget { Android }
    public enum ScriptingImplementation { IL2CPP }
    public enum AndroidArchitecture { ARM64 }
    public enum AndroidSdkVersions { AndroidApiLevel24 = 24, AndroidApiLevel34 = 34 }
    public enum MobileTextureSubtarget { ASTC }
    public enum ManagedStrippingLevel { Medium }
    public enum BuildOptions { None }

    public class SerializedProperty
    {
        public UnityEngine.Object objectReferenceValue { get; set; }
        public string stringValue { get; set; }
        public int arraySize => 16;
        public SerializedProperty GetArrayElementAtIndex(int i) => this;
        public void InsertArrayElementAtIndex(int i) { }
    }

    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object obj) { }
        public SerializedProperty FindProperty(string path) => new SerializedProperty();
        public void ApplyModifiedPropertiesWithoutUndo() { }
    }

    public static class AssetDatabase
    {
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string path) => new[] { new UnityEngine.Object() };
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object => null;
        public static void CreateAsset(UnityEngine.Object asset, string path) { }
        public static void SaveAssets() { }
        public static void Refresh() { }
    }

    public static class PrefabUtility
    {
        public static void SaveAsPrefabAsset(UnityEngine.GameObject instance, string path) { }
    }

    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string path, bool enabled) { } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } }

    public static class PlayerSettings
    {
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static string bundleVersion { get; set; }
        public static UnityEngine.UIOrientation defaultInterfaceOrientation { get; set; }
        public static bool allowedAutorotateToPortrait { get; set; }
        public static bool allowedAutorotateToPortraitUpsideDown { get; set; }
        public static bool allowedAutorotateToLandscapeLeft { get; set; }
        public static bool allowedAutorotateToLandscapeRight { get; set; }
        public static bool stripEngineCode { get; set; }
        public static void SetApplicationIdentifier(BuildTargetGroup g, string id) { }
        public static void SetScriptingBackend(BuildTargetGroup g, ScriptingImplementation b) { }
        public static void SetUseDefaultGraphicsAPIs(BuildTarget t, bool auto) { }
        public static void SetGraphicsAPIs(BuildTarget t, UnityEngine.Rendering.GraphicsDeviceType[] apis) { }
        public static void SetManagedStrippingLevel(BuildTargetGroup g, ManagedStrippingLevel l) { }

        public static class Android
        {
            public static int bundleVersionCode { get; set; }
            public static AndroidArchitecture targetArchitectures { get; set; }
            public static AndroidSdkVersions minSdkVersion { get; set; }
            public static AndroidSdkVersions targetSdkVersion { get; set; }
        }
    }

    public static class EditorUserBuildSettings
    {
        public static MobileTextureSubtarget androidBuildSubtarget { get; set; }
        public static void SwitchActiveBuildTarget(BuildTargetGroup g, BuildTarget t) { }
    }

    public class BuildPlayerOptions
    {
        public string[] scenes { get; set; }
        public string locationPathName { get; set; }
        public BuildTarget target { get; set; }
        public BuildOptions options { get; set; }
    }

    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o) => new Build.Reporting.BuildReport(); }

    namespace Build.Reporting
    {
        public enum BuildResult { Succeeded, Failed }
        public struct BuildSummary { public BuildResult result; public ulong totalSize; public int totalErrors; }
        public class BuildReport { public BuildSummary summary; }
    }

    namespace SceneManagement
    {
        public enum NewSceneSetup { EmptyScene }
        public enum NewSceneMode { Single }
        public class Scene { }
        public static class EditorSceneManager
        {
            public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => new Scene();
            public static bool SaveScene(Scene s, string path) => true;
        }
    }

    namespace Animations
    {
        public enum AnimatorControllerParameterType { Float, Bool }
        public enum AnimatorConditionMode { If, IfNot, Greater, Less }
        public class AnimatorStateTransition
        {
            public bool hasExitTime { get; set; }
            public float duration { get; set; }
            public void AddCondition(AnimatorConditionMode mode, float threshold, string param) { }
        }
        public class AnimatorState
        {
            public AnimatorStateTransition AddTransition(AnimatorState dest) => new AnimatorStateTransition();
        }
        public class AnimatorStateMachine
        {
            public AnimatorState defaultState { get; set; }
            public AnimatorState AddState(string name) => new AnimatorState();
            public AnimatorStateTransition AddAnyStateTransition(AnimatorState dest) => new AnimatorStateTransition();
        }
        public class AnimatorControllerLayer { public AnimatorStateMachine stateMachine { get; } = new AnimatorStateMachine(); }
        public class AnimatorController : UnityEngine.RuntimeAnimatorController
        {
            public AnimatorControllerLayer[] layers { get; } = new[] { new AnimatorControllerLayer() };
            public static AnimatorController CreateAnimatorControllerAtPath(string path) => new AnimatorController();
            public void AddParameter(string name, AnimatorControllerParameterType type) { }
        }
    }
}
