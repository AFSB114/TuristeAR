using UnityEngine;
using UnityEngine.Video;
using UnityEngine.XR.Interaction.Toolkit;

public class SimpleVRVideoPlayer : MonoBehaviour
{
    [Header("Video Settings")]
    public VideoPlayer videoPlayer;
    public RenderTexture renderTexture;
    public VideoClip videoClip;
    
    [Header("Speed Control")]
    [Range(0.25f, 3.0f)]
    [Tooltip("Video playback speed - 1.0 is normal speed")]
    public float playbackSpeed = 1.0f;
    
    [Header("Audio")]
    public AudioSource audioSource;
    [Tooltip("Optional: Use separate audio file instead of video's audio")]
    public AudioClip separateAudioClip;
    [Tooltip("Use separate audio file instead of video audio")]
    public bool useSeparateAudio = false;
    [Range(0f, 1f)]
    public float volume = 1f;
    
    private XRBaseInteractable interactable;
    private Renderer screenRenderer;

    void Start()
    {
        SetupVideo();
        SetupXRInteraction();
        StartVideo();
    }
        
    void SetupVideo()
    {
        // Configurar Video Player
        if (videoPlayer == null)
            videoPlayer = GetComponent<VideoPlayer>();
        
        // FORZAR creación de RenderTexture única SIEMPRE
        string uniqueName = $"VideoRT_{gameObject.name}_{gameObject.GetInstanceID()}";
        renderTexture = new RenderTexture(1920, 1080, 0);
        renderTexture.name = uniqueName;
        renderTexture.Create();
        
        Debug.Log($"FORCED unique RenderTexture: {uniqueName} for video: {videoClip?.name}");

        // Configurar Video Player con VERIFICACIONES
        if (videoClip == null)
        {
            Debug.LogError($"NO VIDEO CLIP assigned to {gameObject.name}!");
            return;
        }
        
        videoPlayer.clip = videoClip;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = renderTexture;
        videoPlayer.isLooping = true;
        videoPlayer.playOnAwake = false;
        videoPlayer.playbackSpeed = playbackSpeed;
        
        Debug.Log($"VideoPlayer setup - Clip: {videoClip.name}, RenderTexture: {renderTexture.name}");
        
        // Configurar Audio
        if (audioSource != null)
        {
            if (useSeparateAudio && separateAudioClip != null)
            {
                // Usar audio separado (MP3)
                videoPlayer.audioOutputMode = VideoAudioOutputMode.None; // Desactivar audio del video
                audioSource.clip = separateAudioClip;
                audioSource.volume = volume;
                audioSource.pitch = playbackSpeed;
                audioSource.loop = true; // Para que coincida con el loop del video
                audioSource.playOnAwake = false;
                Debug.Log("Using separate audio file");
            }
            else
            {
                // Usar audio del video
                videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
                videoPlayer.SetTargetAudioSource(0, audioSource);
                audioSource.volume = volume;
                audioSource.pitch = playbackSpeed;
                Debug.Log("Using video's integrated audio");
            }
        }
        else
        {
            // Sin audio
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        }
        
        // FORZAR Material único para cada instancia
        screenRenderer = GetComponent<Renderer>();
        if (screenRenderer != null)
        {
            // Crear material completamente nuevo
            Material baseMaterial = screenRenderer.sharedMaterial;
            Material uniqueMaterial = new Material(baseMaterial);
            
            string materialName = $"VideoMaterial_{gameObject.name}_{gameObject.GetInstanceID()}";
            uniqueMaterial.name = materialName;
            uniqueMaterial.SetTexture("_MainTex", renderTexture);
            
            // FORZAR asignación del material único
            screenRenderer.material = uniqueMaterial;
            screenRenderer.sharedMaterial = uniqueMaterial;
            
            Debug.Log($"FORCED unique material: {materialName} with RenderTexture: {renderTexture.name}");
        }
    }

    void SetupXRInteraction()
    {
        // Añadir XR Interactable
        interactable = GetComponent<XRBaseInteractable>();
        if (interactable == null)
        {
            interactable = gameObject.AddComponent<XRSimpleInteractable>();
        }

        // Añadir Collider si no existe
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            gameObject.AddComponent<BoxCollider>();
        }

        // Evento XR - cambiar velocidad al hacer clic
        interactable.selectEntered.AddListener(OnXRClick);
        interactable.hoverEntered.AddListener(OnXRHoverEnter);
        interactable.hoverExited.AddListener(OnXRHoverExit);
    }

    void StartVideo()
    {
        if (videoClip == null)
        {
            Debug.LogError($"Cannot start video - No VideoClip assigned to {gameObject.name}");
            return;
        }
        
        if (videoPlayer == null)
        {
            Debug.LogError($"Cannot start video - No VideoPlayer found on {gameObject.name}");
            return;
        }
        
        videoPlayer.Play();
        
        // Si usamos audio separado, reproducirlo también
        if (useSeparateAudio && audioSource != null && separateAudioClip != null)
        {
            audioSource.Play();
        }
        
        Debug.Log($"=== STARTING VIDEO ===");
        Debug.Log($"GameObject: {gameObject.name}");
        Debug.Log($"VideoClip: {videoClip.name}"); 
        Debug.Log($"RenderTexture: {renderTexture?.name}");
        Debug.Log($"Speed: {playbackSpeed}x");
        Debug.Log($"===================");
    }

    // Cuando haces clic con XR Ray - Cambiar velocidad
    void OnXRClick(SelectEnterEventArgs args)
    {
        CycleSpeed();
    }

    // Hover effects
    void OnXRHoverEnter(HoverEnterEventArgs args)
    {
        if (screenRenderer != null)
        {
            screenRenderer.material.SetFloat("_Brightness", 1.2f);
        }
    }

    void OnXRHoverExit(HoverExitEventArgs args)
    {
        if (screenRenderer != null)
        {
            screenRenderer.material.SetFloat("_Brightness", 1.0f);
        }
    }

    // Cambiar velocidad en ciclo: 1x → 1.5x → 2x → 0.5x → 1x
    void CycleSpeed()
    {
        if (playbackSpeed == 1.0f)
        {
            SetSpeed(1.5f);
        }
        else if (playbackSpeed == 1.5f)
        {
            SetSpeed(2.0f);
        }
        else if (playbackSpeed == 2.0f)
        {
            SetSpeed(0.5f);
        }
        else
        {
            SetSpeed(1.0f);
        }
    }

    // Establecer velocidad específica
    public void SetSpeed(float speed)
    {
        playbackSpeed = Mathf.Clamp(speed, 0.25f, 3.0f);
        
        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.playbackSpeed = playbackSpeed;
            
            // Ajustar audio según el tipo
            if (audioSource != null)
            {
                audioSource.pitch = playbackSpeed;
                
                // Si usamos audio separado, también ajustar su velocidad de reproducción
                if (useSeparateAudio && audioSource.isPlaying)
                {
                    // Mantener sincronización con el video
                    audioSource.time = (float)(videoPlayer.time % audioSource.clip.length);
                }
            }
            
            Debug.Log($"Speed changed to: {playbackSpeed}x");
        }
    }

    // Métodos públicos para control de audio
    public void SetNormalSpeed() => SetSpeed(1.0f);
    public void SetSlowMotion() => SetSpeed(0.5f);
    public void SetFastSpeed() => SetSpeed(1.5f);
    public void SetDoubleSpeed() => SetSpeed(2.0f);
    
    // Controles adicionales de audio
    public void ToggleAudioMode()
    {
        useSeparateAudio = !useSeparateAudio;
        SetupVideo(); // Reconfigurar audio
        if (videoPlayer.isPlaying)
        {
            StartVideo(); // Reiniciar con nueva configuración
        }
    }
    
    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);
        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }

    // Aplicar cambios del Inspector en tiempo real
    void Update()
    {
        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            // Si cambias la velocidad en el Inspector, se aplica automáticamente
            if (!Mathf.Approximately(videoPlayer.playbackSpeed, playbackSpeed))
            {
                SetSpeed(playbackSpeed);
            }
        }

        #if UNITY_EDITOR
        // Control con teclas en Editor
        if (Input.GetKeyDown(KeyCode.Space))
        {
            CycleSpeed();
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            SetNormalSpeed();
        }
        #endif
    }

    void OnDestroy()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(OnXRClick);
            interactable.hoverEntered.RemoveListener(OnXRHoverEnter);
            interactable.hoverExited.RemoveListener(OnXRHoverExit);
        }
        
        if (renderTexture != null)
        {
            renderTexture.Release();
        }
    }
}