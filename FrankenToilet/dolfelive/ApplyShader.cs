using UnityEngine;

namespace FrankenToilet.dolfelive;

public sealed class ApplyShader : MonoBehaviour
{
    private static readonly int Tint = Shader.PropertyToID(name: "_Tint");
    public Material overlayMaterial = null!;
    public bool includeInactive = true;
    
    public Color redColor = new(r: 251 / 255f, g: 51 / 255f, b: 132 / 255f);
    public Color blueColor = new(r: 34 / 255f, g: 7 / 255f, b: 179 / 255f);
    public Color blackColor = new(r: 0f / 255f, g: 0f / 255f, b: 0f / 255f);
    
    public float blackDuration = 0.08f;
    public float colorDuration = 0.5f;
    
    private int _cycleIndex = 0;
    private float _cycleTimer = 0f;
    
    private void Start()
    {
        var renderers = FindObjectsOfType<Renderer>(includeInactive: includeInactive);
        
        for (var i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            
            if (!r) continue;
            if (r.GetComponentInParent<Camera>()) continue;
            
            var original = r.sharedMaterials;
            var len      = original.Length;
            
            var combined = new Material[len + 1];
            
            for (var j = 0; j < len; j++)
                combined[j] = original[j];
            
            combined[len] = overlayMaterial;
            
            r.materials = combined;
        }
    }
    
    private void Update()
    {
        if (!overlayMaterial) return;
        
        _cycleTimer += Time.deltaTime;
        var currentDuration = _cycleIndex == 0 || _cycleIndex == 3 ? blackDuration : colorDuration;
        
        if (_cycleTimer >= currentDuration)
        {
            _cycleTimer -= currentDuration;
            _cycleIndex =  (_cycleIndex + 1) % 6;
        }
        
        var fromColor = GetColorForIndex(index: _cycleIndex);
        var toColor   = GetColorForIndex(index: (_cycleIndex + 1) % 6);
        
        var t            = _cycleTimer / currentDuration;
        var currentColor = Color.Lerp(a: fromColor, b: toColor, t: t);
        
        overlayMaterial.SetColor(nameID: Tint, value: currentColor);
    }
    
    private Color GetColorForIndex(int index)
    {
        return index == 0 ? blackColor :
               index == 1 ? blueColor :
               index == 2 ? redColor :
               index == 3 ? blackColor :
               index == 4 ? redColor : blueColor;
    }
}