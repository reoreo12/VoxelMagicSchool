// 아이템 아이콘 굽기 설정(채집 재료·씨앗·농작물·물고기 공용): 아이콘 크기·촬영 각도·조명·축소 기준·색 수·외곽선 색·출력 폴더. ItemIconBaker가 읽는다.
using UnityEngine;

namespace VoxelMagic.EditorTools
{
    [CreateAssetMenu(menuName = "VoxelMagic/Tools/Gather Icon Settings", fileName = "GatherIconSettings")]
    public sealed class GatherIconSettings : ScriptableObject
    {
        [Tooltip("출력 PNG 한 변 (외곽선 포함, UI_SPEC 7-3: 16)")]
        [SerializeField, Min(8)] private int _iconSize = 16;
        [Tooltip("모델이 차지할 안쪽 칸 수 = 아이콘 크기 − 2 × 이 값 (외곽선 1px 자리)")]
        [SerializeField, Min(1)] private int _margin = 1;
        [Tooltip("촬영 해상도 = 아이콘 크기 × 이 값")]
        [SerializeField, Min(2)] private int _supersample = 16;
        [Tooltip("카메라 내려다보는 각도 (도)")]
        [SerializeField] private float _pitch = 30f;
        [Tooltip("카메라 좌우 각도 (도)")]
        [SerializeField] private float _yaw = 35f;
        [SerializeField] private Vector3 _lightEuler = new Vector3(40f, -30f, 0f);
        [SerializeField, Min(0f)] private float _lightIntensity = 1.1f;
        [SerializeField] private Color _ambient = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("칸 안에서 모델이 이 비율 이상 덮어야 칠한다")]
        [SerializeField, Range(0.05f, 0.95f)] private float _coverage = 0.4f;
        [Tooltip("아이콘 한 장에 쓸 색 수 (외곽선 제외)")]
        [SerializeField, Range(2, 16)] private int _colors = 7;
        [Tooltip("외곽선 색 (지팡이 아이콘과 같은 진한 갈색)")]
        [SerializeField] private Color32 _outline = new Color32(43, 29, 34, 255);
        [SerializeField] private string _outputFolder = "Assets/_Project/Art/UI/item_icons/gather";
        [Tooltip("씨앗·농작물·물고기 아이콘 출력 폴더")]
        [SerializeField] private string _farmFishOutputFolder = "Assets/_Project/Art/UI/item_icons/farm_fish";

        public int IconSize => _iconSize;
        public int Margin => _margin;
        public int Supersample => _supersample;
        public float Pitch => _pitch;
        public float Yaw => _yaw;
        public Vector3 LightEuler => _lightEuler;
        public float LightIntensity => _lightIntensity;
        public Color Ambient => _ambient;
        public float Coverage => _coverage;
        public int Colors => _colors;
        public Color32 Outline => _outline;
        [Tooltip("아이템별 조정 (각도·덮임 기준·꼭 남길 색). 목록에 없는 아이템은 위 기본값")]
        [SerializeField] private IconOverride[] _overrides = new IconOverride[0];

        public string FarmFishOutputFolder => _farmFishOutputFolder;
        public string OutputFolder => _outputFolder;

        /// <summary>그 아이템의 조정 (없으면 null).</summary>
        public IconOverride FindOverride(Object item)
        {
            if (item == null || _overrides == null) return null;
            foreach (var o in _overrides) if (o != null && o.Item == item) return o;
            return null;
        }
    }

    /// <summary>아이템 하나의 아이콘 조정: 납작한 물고기를 옆·대각선으로 찍기, 눈처럼 작은 부분을 1px로라도 남기기, 가는 부분은 숨기고 손으로 덧칠.</summary>
    [System.Serializable]
    public sealed class IconOverride
    {
        [SerializeField] private Object _item;
        [SerializeField] private bool _overrideAngle;
        [SerializeField] private float _pitch = 10f;
        [SerializeField] private float _yaw = 90f;
        [Tooltip("화면 안에서 돌리는 각도(도). 길쭉한 것을 대각선으로 눕혀 칸을 더 쓰게")]
        [SerializeField] private float _roll;
        [Tooltip("0이면 기본 덮임 기준")]
        [SerializeField, Range(0f, 0.95f)] private float _coverage;
        [SerializeField] private KeepColor[] _keepColors = new KeepColor[0];
        [Tooltip("켜면 모델 메시 공간(FBX 원래 축) 이 범위 안에 중심이 있는 면은 그리지 않는다. 아이콘 크기 맞춤에는 그대로 들어가 자리가 남는다 (그 자리에 덧칠 픽셀로 직접 그림)")]
        [SerializeField] private bool _hideRegion;
        [SerializeField] private Vector3 _hideMin = new Vector3(-1f, -1f, -1f);
        [SerializeField] private Vector3 _hideMax = new Vector3(1f, 1f, 1f);
        [Tooltip("다 구운 뒤 덧칠할 픽셀 (왼쪽 위가 0,0). 16칸에서 자동으로는 안 살아나는 가는 부분(메기 S자 수염 등)을 손으로 찍는다. 외곽선을 그린 뒤에 얹어 1px 그대로 남는다")]
        [SerializeField] private PaintPixel[] _paint = new PaintPixel[0];

        public Object Item => _item;
        public bool OverrideAngle => _overrideAngle;
        public float Pitch => _pitch;
        public float Yaw => _yaw;
        public float Roll => _roll;
        public float Coverage => _coverage;
        public KeepColor[] KeepColors => _keepColors ?? new KeepColor[0];
        public PaintPixel[] Paint => _paint ?? new PaintPixel[0];

        public bool Hides(Vector3 meshPoint)
            => _hideRegion && meshPoint.x >= _hideMin.x && meshPoint.y >= _hideMin.y && meshPoint.z >= _hideMin.z
               && meshPoint.x <= _hideMax.x && meshPoint.y <= _hideMax.y && meshPoint.z <= _hideMax.z;
    }

    /// <summary>아이콘 한 칸 덧칠 (왼쪽 위 기준 좌표).</summary>
    [System.Serializable]
    public sealed class PaintPixel
    {
        [SerializeField] private Vector2Int _pixel;
        [SerializeField] private Color32 _color = new Color32(43, 29, 34, 255);

        public Vector2Int Pixel => _pixel;
        public Color32 Color => _color;
    }

    /// <summary>모델 팔레트에서 이 색(source)이 칸 안에 조금이라도(minCoverage) 보이면 그 칸을 output 색으로 꼭 칠한다. 색 줄이기에서 빠진다.</summary>
    [System.Serializable]
    public sealed class KeepColor
    {
        [SerializeField] private Color32 _source = new Color32(85, 60, 43, 255);
        [SerializeField] private Color32 _output = new Color32(43, 29, 34, 255);
        [SerializeField, Range(0.01f, 0.95f)] private float _minCoverage = 0.08f;
        [Tooltip("켜면 가장 많이 덮인 칸 하나만 칠한다 (1px 콩눈)")]
        [SerializeField] private bool _onePixel = true;

        public Color32 Source => _source;
        public Color32 Output => _output;
        public float MinCoverage => _minCoverage;
        public bool OnePixel => _onePixel;
    }
}
