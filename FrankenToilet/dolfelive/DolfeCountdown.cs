using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FrankenToilet.dolfelive;

public sealed class DolfeCountdown : MonoBehaviour
{
    public float timeLeft = 20;
    public TextMeshProUGUI textPrefab = null!;
    public Transform container = null!;
    public AudioClip timeRunOutClip = null!;
    public float minShakeAmount = 0.75f;
    public float maxShakeAmount = 2.75f;
    public float charSpacing = 15f;
    public float maxPulseInterval = 1f;
    public float minPulseInterval = 0.1f;
    public float flashDuration = 0.1f;
    public bool countingDown = false;
    public bool _sinSpawned = false;
    
    private List<TextMeshProUGUI> _charTexts = new();
    private string _lastStr = "";
    private float _pulseTimer = 0f;
    private float _rainbowTimer = 0f;
    private float _randomTime = 90f;
    private AudioSource _audioSource = null!;
    private bool _audioPaused = false;
    
    private void Start()
    {
        _randomTime         = Random.Range(minInclusive: 60f, maxInclusive: 900f);
        _audioSource        = gameObject.AddComponent<AudioSource>();
        _audioSource.clip   = timeRunOutClip;
        _audioSource.volume = PrefsManager.Instance.GetFloat(key: "allVolume");
    }
    
    private void RemakeStr(string newStr)
    {
        if (newStr.Length != _lastStr.Length)
        {
            foreach (var txt in _charTexts)
                Destroy(obj: txt.gameObject);
            _charTexts.Clear();
            
            var totalWidth    = (newStr.Length - 1) * charSpacing;
            var startX        = -totalWidth;
            var localPosition = gameObject.transform.localPosition;
            localPosition.x                    = startX;
            gameObject.transform.localPosition = localPosition;
            
            for (var i = 0; i < newStr.Length; i++)
            {
                var newText = Instantiate(original: textPrefab, parent: container, worldPositionStays: false);
                _charTexts.Add(item: newText);
            }
            
            _lastStr = newStr;
        }
    }
    
    private void RainbowCountdown()
    {
        _rainbowTimer += Time.deltaTime;
        var baseTime  = _randomTime;
        var amplitude = 50f;
        var speed     = 0.5f;
        
        var currentTime = baseTime + (Mathf.Sin(f: Time.time * speed) * amplitude);
        var t           = TimeSpan.FromSeconds(value: currentTime);
        var displayStr  = $"{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";
        
        RemakeStr(newStr: displayStr);
        
        for (var i = 0; i < displayStr.Length; i++)
        {
            var movementOffset = (_rainbowTimer * 0.3f) % 1f;
            var hueOffset      = (movementOffset + ((float)i / displayStr.Length)) % 1f;
            var color          = Color.HSVToRGB(H: hueOffset, S: 1f, V: 1f);
            var colorTag       = $"color=#{color.ToHexString()}";
            
            var wobbleAmount = Mathf.Sin(f: (_rainbowTimer * 2f) + (i * 0.5f)) * 3f;
            
            _charTexts[index: i].text = MapToAtlas(val: displayStr[index: i], extraTag: colorTag);
            _charTexts[index: i].rectTransform.anchoredPosition =
                new Vector2(x: (i * charSpacing) + wobbleAmount, y: 0);
        }
    }
    
    private void Update()
    {
        if (!countingDown)
        {
            RainbowCountdown();
            
            return;
        }
        
        if (!_sinSpawned)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                _sinSpawned = true;
                DolfePlugin.SpawnSin();
            }
            
            if (timeLeft <= 8.775542f && timeLeft != 0f && !_audioSource.isPlaying && !_audioPaused)
            {
                _audioSource.Play();
                _audioPaused = false;
            }
            
            if (Time.deltaTime == 0f)
            {
                _audioSource.Pause();
                _audioPaused = true;
            }
            else if (_audioPaused) _audioPaused = false;
        }
        
        timeLeft = Mathf.Clamp(value: timeLeft, min: 0f, max: float.MaxValue);
        
        var minutes = (int)(timeLeft / 60);
        var seconds = timeLeft - (minutes * 60);
        
        var unmappedStr = $"{minutes:00}:{seconds:00.00}";
        
        RemakeStr(newStr: unmappedStr);
        
        var normalizedTime = timeLeft > 10 ? 1f : timeLeft / 10f;
        var pulseInterval  = Mathf.Lerp(a: minPulseInterval, b: maxPulseInterval, t: normalizedTime);
        var currentShake   = Mathf.Lerp(a: maxShakeAmount, b: minShakeAmount, t: normalizedTime);
        
        _pulseTimer += Time.deltaTime;
        
        var REDTIME  = timeLeft <= 0 || _pulseTimer % pulseInterval < flashDuration;
        var colorTag = REDTIME ? $"color=#FF0000FF" : "";
        
        for (var i = 0; i < unmappedStr.Length; i++)
        {
            var offsetX = Random.Range(minInclusive: -currentShake, maxInclusive: currentShake);
            var offsetY = Random.Range(minInclusive: -currentShake, maxInclusive: currentShake);
            _charTexts[index: i].text = MapToAtlas(val: unmappedStr[index: i], extraTag: colorTag);
            _charTexts[index: i].rectTransform.anchoredPosition =
                new Vector2(x: (i * charSpacing) + offsetX, y: offsetY);
        }
    }
    
    private string MapToAtlas(char val, string extraTag)
    {
        switch (val)
        {
        case '0': return $"<sprite name=\"Zero\" {extraTag}>";
        case '1': return $"<sprite name=\"One\" {extraTag}>";
        case '2': return $"<sprite name=\"Two\" {extraTag}>";
        case '3': return $"<sprite name=\"Three\" {extraTag}>";
        case '4': return $"<sprite name=\"Four\" {extraTag}>";
        case '5': return $"<sprite name=\"Five\" {extraTag}>";
        case '6': return $"<sprite name=\"Six\" {extraTag}>";
        case '7': return $"<sprite name=\"Seven\" {extraTag}>";
        case '8': return $"<sprite name=\"Eight\" {extraTag}>";
        case '9': return $"<sprite name=\"Nine\" {extraTag}>";
        case ':': return $"<sprite name=\":\" {extraTag}>";
        case '.': return $"<sprite name=\"Period\" {extraTag}>";
        default:
            Debug.LogError(message: $"Undefined character: {val}");
            
            return "ERROR";
        }
    }
    
    public void StartTimer()
    {
        if (_audioPaused)
            _audioSource.UnPause();
    }
    
    public void StopTimer()
    {
        if (_audioSource.isPlaying)
        {
            _audioSource.Pause();
            _audioPaused = true;
        }
    }
}