using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// ReSharper disable UnnecessaryWhitespace

namespace FrankenToilet.dolfelive;

public sealed class Sin : MonoBehaviour
{
    public bool disabledMusic = false;
    
    // Audio
    public AudioClip zenRelease = null!;
    public AudioClip actionsNBanger = null!;
    public float audioDelay = 0.75f;
    
    // Visuals
    public Image image = null!;
    public GameObject trailPrefab = null!;
    
    // Trail
    public float trailDuration = 1f;
    public float trailGap = 4.18f;
    public float trailBehindDistance = 3.5f;
    public int trailSpawnSpeed = 30; // x a sec,
    public Vector2 trailSizeRange = new(x: 9f, y: 13.1f);
    private float trailSpawnTimer = 0.1f;
    
    private float trailSpawnDelay
    {
        get { return 1f / trailSpawnSpeed; }
    }
    
    private Transform trailParent = null!;
    
    // Follow
    public float baseFollowSpeed = 60f;
    public float speedMultiplier = 1.02f;
    public float recordInterval = 0.1f;
    
    private struct PathEvent
    {
        public Vector3 position;
        public bool isPortal;
        public Vector3 portalDest;
    }
    
    private Queue<PathEvent> pathPoints = new();
    private float lastRecordTime;
    
    // Circle motion
    public float circleRadius = 10f;
    public float circleSpeed = 15f;
    public float descentSpeed = 14f;
    
    // Animation
    public float animFPS = 13f;
    public Sprite[] frames = null!;
    
    // Countdown
    public DolfeCountdown? countdown = null!;
    
    // State
    private bool beginChase = false;
    private bool playerKilled = false;
    
    // refs
    private AudioSource _audioSource = null!;
    private AudioSource _musicSource = null!;
    
    private Transform? cam
    {
        get { return NewMovement.instance?.cc?.cam.transform; }
    }
    
    // Animation state
    private int _index;
    private float _timer;
    
    private void Start()
    {
        Camera.main.useOcclusionCulling = false;
        
        trailParent = new GameObject(name: "trailParent").transform;
        
        if (frames.Length > 0) image.sprite = frames[0];
        
        _audioSource        = GetComponent<AudioSource>();
        _audioSource.volume = PrefsManager.Instance.GetFloat(key: "allVolume");
        
        var musicPlayerGO = new GameObject(name: "Music player");
        musicPlayerGO.transform.parent = transform;
        _musicSource                   = musicPlayerGO.AddComponent<AudioSource>();
        _musicSource.volume            = PrefsManager.Instance.GetFloat(key: "musicVolume");
        _musicSource.clip              = actionsNBanger;
        
        var audioChildren = transform.Find(n: "AudioSources").GetComponents<AudioSource>();
        foreach (var child in audioChildren)
        {
            child.maxDistance *= 1.2f;
            child.volume      =  PrefsManager.Instance.GetFloat(key: "allVolume");
            
            if (child.clip.name == "sinBells") child.maxDistance = 15;
            
            if (child.clip.name == "sinHORN") child.volume *= 1.5f;
        }
        
        _musicSource.loop = true;
        
        StartCoroutine(routine: playSounds());
        StartCoroutine(routine: SpawnCircles());
    }
    
    private IEnumerator playSounds()
    {
        disabledMusic = true;
        MusicManager.Instance.FadeOut(newFadeoutSpeed: 1f);
        _audioSource.PlayOneShot(clip: zenRelease, tracked: true);
        
        yield return new WaitForSeconds(seconds: audioDelay);
        
        _musicSource.Play(tracked: true);
    }
    
    private IEnumerator SpawnCircles()
    {
        var startPos         = transform.position;
        var angle            = 0f;
        var circlesCompleted = 0;
        var startTime        = Time.time;
        
        while (circlesCompleted < 9)
        {
            var x = Mathf.Cos(f: angle) * circleRadius;
            var z = Mathf.Sin(f: angle) * circleRadius;
            
            var elapsed = Time.time - startTime;
            var y       = startPos.y - (descentSpeed * elapsed);
            
            transform.position = new Vector3(x: startPos.x + x, y: y, z: startPos.z + z);
            
            angle += circleSpeed * Time.deltaTime;
            
            if (angle >= Mathf.PI * 2)
            {
                angle -= Mathf.PI * 2;
                circlesCompleted++;
            }
            
            yield return null;
        }
        
        beginChase = true;
    }
    
    private void AnimateEye()
    {
        if (frames.Length == 0) return;
        
        _timer += Time.deltaTime;
        if (_timer >= 1f / animFPS)
        {
            _timer       -= 1f / animFPS;
            _index       =  (_index + 1) % frames.Length;
            image.sprite =  frames[_index];
        }
    }
    
    private void DoTrail()
    {
        trailSpawnTimer -= Time.deltaTime;
        if (trailSpawnTimer <= 0)
        {
            trailSpawnTimer = trailSpawnDelay;
            var randomPosOffset = new Vector3(
                x: Random.Range(minInclusive: -trailGap, maxInclusive: trailGap),
                y: Random.Range(minInclusive: -trailGap, maxInclusive: trailGap),
                z: 0f
            );
            var trailOrigin = transform.position - (transform.forward * trailBehindDistance);
            if (cam != null)
            {
                var awayFromCamera = (transform.position - cam.position).normalized;
                if (awayFromCamera.sqrMagnitude > 0.0001f)
                    trailOrigin = transform.position + (awayFromCamera * trailBehindDistance);
            }
            
            var trail = Instantiate(
                original: trailPrefab,
                position: trailOrigin + randomPosOffset,
                rotation: Quaternion.identity,
                parent: trailParent
            );
            var sTrail = trail.AddComponent<SinTrail>();
            sTrail.GetComponent<Renderer>().material.renderQueue = 3999;
            sTrail.duration                                      = trailDuration;
            sTrail.trailSizeRange                                = trailSizeRange;
            Destroy(obj: trail, t: trailDuration);
        }
    }
    
    public void OnTeleport(Vector3 StartPos, Vector3 EndPos)
    {
        PathEvent pEvent = new();
        pEvent.position   = StartPos;
        pEvent.isPortal   = true;
        pEvent.portalDest = EndPos;
        pathPoints.Enqueue(item: pEvent);
    }
    
    private void RecordCameraPath()
    {
        if (Time.time - lastRecordTime >= recordInterval)
        {
            PathEvent pEvent = new();
            pEvent.position = cam!.position;
            pathPoints.Enqueue(item: pEvent);
            lastRecordTime = Time.time;
            
            if (pathPoints.Count > 100)
            {
                var pe = pathPoints.Dequeue();
            }
        }
    }
    
    private void FollowPath()
    {
        if (pathPoints.Count == 0) return;
        
        var distanceToCam = Vector3.Distance(a: transform.position, b: NewMovement.instance.transform.position);
        if (distanceToCam < 2f)
        {
            NewMovement.Instance.GetHurt(damage: 999, invincible: false, ignoreInvincibility: true);
            SHUTUP();
            playerKilled = true;
        }
        
        Vector3 targetPoint;
        if (distanceToCam < 10f)
            targetPoint = NewMovement.instance.transform.position;
        else
            targetPoint = pathPoints.Peek().position;
        countdown?.timeLeft = distanceToCam - 3f;
        
        var dynamicSpeed = baseFollowSpeed + ((distanceToCam > 60f ? distanceToCam - 60f : 0f) * speedMultiplier);
        
        var direction = (targetPoint - transform.position).normalized;
        transform.position += direction * (dynamicSpeed * Time.deltaTime);
        
        if (Vector3.Distance(a: transform.position, b: targetPoint) < 2f)
        {
            var current = pathPoints.Dequeue();
            if (current.isPortal)
                transform.position = current.portalDest;
        }
    }
    
    private void LookAtCamera()
    {
        if (cam == null) return;
        
        var toCamera = cam!.position - transform.position;
        
        if (toCamera.sqrMagnitude < 0.0001f) return;
        
        transform.rotation = Quaternion.LookRotation(forward: toCamera, upwards: Vector3.up);
    }
    
    private void Update()
    {
        AnimateEye();
        DoTrail();
        LookAtCamera();
        
        if (!beginChase) return;
        if (playerKilled) return;
        
        RecordCameraPath();
        FollowPath();
    }
    
    private void SHUTUP()
    {
        // return;
        var audioChildren = transform.Find(n: "AudioSources").GetComponents<AudioSource>();
        foreach (var child in audioChildren)
        {
            child.loop   = false;
            child.volume = 0f;
            child.Stop();
        }
    }
}

public sealed class SinTrail : MonoBehaviour
{
    public float duration = 2f;
    public Vector2 trailSizeRange = new(x: 1.8f, y: 2.2f);
    
    private float _size = 1f;
    private float _startSize;
    private float _elapsed = 0f;
    
    private void Start()
    {
        _size      = Random.Range(minInclusive: trailSizeRange.x, maxInclusive: trailSizeRange.y);
        _startSize = _size;
    }
    
    private void Update()
    {
        _elapsed += Time.deltaTime;
        var t = duration > 0f ? Mathf.Clamp01(value: _elapsed / duration) : 1f;
        _size                = Mathf.Lerp(a: _startSize, b: 0f, t: t);
        transform.localScale = new Vector3(x: _size, y: _size, z: _size);
    }
}