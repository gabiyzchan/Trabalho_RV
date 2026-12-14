using UnityEngine;

/// <summary>
/// Mantém o móvel em pé e apoiado no chão ao ser solto pelo usuário em VR.
/// Conecte o método SnapToFloor() ao evento Select Exited do XR Grab Interactable.
///
/// Em repouso o móvel fica cinemático (não cai, não escorrega, não "voa" ao dar Play).
/// Durante o grab o XR Grab Interactable assume o controle do movimento; ao soltar,
/// o objeto é reassentado no chão e volta ao repouso cinemático.
/// </summary>
public class FloorSnapConstraint : MonoBehaviour
{
    [Tooltip("Altura Y do piso da sua cena (normalmente 0)")]
    public float floorY = 0f;

    [Tooltip("Se marcado, mantém o móvel sempre em pé mesmo enquanto estiver sendo segurado")]
    public bool keepUprightAlways = true;

    [Tooltip("Se marcado, o móvel fica cinemático em repouso (recomendado para não sair voando)")]
    public bool kinematicWhenResting = true;

    private Collider _collider;
    private Rigidbody _rigidbody;
    private int _snapFramesRemaining;
    private Component _grab;
    private System.Reflection.PropertyInfo _isSelectedProp;
    private bool _wasSelected;

    private void Awake()
    {
        _collider = GetComponentInChildren<Collider>();
        _rigidbody = GetComponent<Rigidbody>();

        if (_rigidbody != null)
        {
            _rigidbody.useGravity = true;
            _rigidbody.linearDamping = 4f;
            _rigidbody.angularDamping = 4f;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        ConfigureGrabForWallCollisions();
    }

    private void Start()
    {
        // Assenta o móvel no chão assim que a cena começa, evitando o "voo" causado
        // por pequenas penetrações de collider ou flutuação inicial.
        SnapToFloor();
        EnterRestState();
    }

    private void ConfigureGrabForWallCollisions()
    {
        var grab = GetComponent("XRGrabInteractable");
        if (grab == null) return;

        _grab = grab;
        _isSelectedProp = grab.GetType().GetProperty("isSelected");

        var grabType = grab.GetType();
        var movementProp = grabType.GetProperty("movementType");
        if (movementProp != null && movementProp.PropertyType.IsEnum)
        {
            // VelocityTracking faz o móvel respeitar colisões com paredes ao ser arrastado
            object velocityTracking = System.Enum.Parse(movementProp.PropertyType, "VelocityTracking");
            movementProp.SetValue(grab, velocityTracking);
        }

        var throwProp = grabType.GetProperty("throwOnDetach");
        if (throwProp != null && throwProp.PropertyType == typeof(bool))
        {
            throwProp.SetValue(grab, false);
        }
    }

    private void Update()
    {
        // Alterna automaticamente entre repouso cinemático e física durante o grab,
        // sem depender de eventos configurados manualmente em cada prefab.
        if (_isSelectedProp == null || _grab == null) return;

        bool selected = (bool)_isSelectedProp.GetValue(_grab);
        if (selected && !_wasSelected)
        {
            BeginGrab();
        }
        else if (!selected && _wasSelected)
        {
            SnapToFloor();
        }
        _wasSelected = selected;
    }

    private void FixedUpdate()
    {
        if (_snapFramesRemaining > 0)
        {
            _snapFramesRemaining--;
            ApplySnapNow();
        }
    }

    private void LateUpdate()
    {
        if (keepUprightAlways)
        {
            KeepUpright();
        }
    }

    /// <summary>
    /// Chame no evento Select Entered do XR Grab Interactable para liberar a física
    /// enquanto o jogador segura o móvel.
    /// </summary>
    public void BeginGrab()
    {
        if (_rigidbody != null && kinematicWhenResting)
        {
            _rigidbody.isKinematic = false;
        }
    }

    /// <summary>
    /// Alinha o móvel na vertical e apoia sua base exatamente no nível do chão.
    /// </summary>
    public void SnapToFloor()
    {
        // Aplica agora e também nos próximos frames de física para anular qualquer impulso de arremesso do VR
        _snapFramesRemaining = 3;
        ApplySnapNow();
        EnterRestState();
    }

    private void ApplySnapNow()
    {
        KeepUpright();

        if (_rigidbody != null && !_rigidbody.isKinematic)
        {
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }

        if (_collider != null)
        {
            float bottomY = _collider.bounds.min.y;
            float deltaY = floorY - bottomY;
            transform.position += new Vector3(0f, deltaY, 0f);
        }
        else
        {
            Vector3 pos = transform.position;
            pos.y = floorY;
            transform.position = pos;
        }
    }

    private void EnterRestState()
    {
        if (_rigidbody == null) return;

        if (!_rigidbody.isKinematic)
        {
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }

        if (kinematicWhenResting)
        {
            // Em repouso o móvel não participa da simulação dinâmica: fica parado
            // onde foi colocado e só volta a se mover quando agarrado.
            _rigidbody.isKinematic = true;
        }
        else
        {
            _rigidbody.Sleep();
        }
    }

    private void KeepUpright()
    {
        Vector3 euler = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
    }
}
