using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Student3D : Student
{
    [SerializeField] private Animator animator;
    [SerializeField] private StudentVFX studentVFX;

    [Header("3D Model Parts")]
    public SkinnedMeshRenderer bodyMesh;
    public MeshFilter hairMesh;
    
    private bool _resting = false;
    private float _workingMultiplier = 1.0f;
    private bool _distracted = false;
    private bool _burnedOut = false;
    private bool _failed = false;
    private bool _victory = false;
    private bool _isDragged = false;

    // --- ¡NUEVO! El silenciador temporal ---
    private bool suppressManagerUpdate = false; 

    public bool Resting { get => _resting; set {_resting = value; animator?.SetBool("Resting", value); } }
    public float WorkingMultiplier { get => _workingMultiplier; set {_workingMultiplier = value; animator?.SetFloat("WorkingMultiplier", value); } }
    public bool Distracted { get => _distracted; set {_distracted = value; animator?.SetBool("Distracted", value); } }
    public bool BurnedOut { get => _burnedOut; set {_burnedOut = value; animator?.SetBool("BurnedOut", value); } }
    public bool Failed { get => _failed; set {_failed = value; animator?.SetBool("Failed", value); } }
    public bool Victory { get => _victory; set {_victory = value; animator?.SetBool("Victory", value); } }
    public bool IsDragged { get => _isDragged; set {_isDragged = value; animator?.SetBool("IsDragged", value); } }

    private Plane dragPlane;
    private Vector3 dragOffset;
    private Camera mainCamera;

    private StudentState lastState;
    private Vector3 baseLocalScale = Vector3.one;
    private Coroutine popCoroutine;
    private StudentSpatialPosture spatialPosture;
    private StudentPersonalityVisuals personalityVisuals;

    [Header("Efecto de Arrastre")]
    public float alturaDeVuelo = 1.5f;

    [Header("Métricas Visuales")]
    public Image stressBar;
    public Image learningBar;

    public StudentVFX GetStudentVFX() {
        return this.studentVFX;
    }

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponentInChildren<Animator>();
        spatialPosture = GetComponent<StudentSpatialPosture>();
        if (spatialPosture == null) spatialPosture = gameObject.AddComponent<StudentSpatialPosture>();
        Transform modelRoot = (animator != null && animator.transform != transform) ? animator.transform : null;
        spatialPosture.Bind(this, modelRoot, animator);
        personalityVisuals = GetComponent<StudentPersonalityVisuals>();
        if (personalityVisuals == null) personalityVisuals = gameObject.AddComponent<StudentPersonalityVisuals>();
        mainCamera = Camera.main;
        studentVFX = GetComponent<StudentVFX>();
        dragPlane = new Plane(Vector3.up, Vector3.zero);
        baseLocalScale = transform.localScale;
        Working();
    }

    public void FailPartial() { animator.SetTrigger("FailPartial"); }
    public void PartialPassed() { animator.SetTrigger("PartialPassed"); }
    public void Grounded() { animator.SetTrigger("Grounded"); }

    private void Working() {
        Resting = false;
        WorkingMultiplier = 1.0f;
        Distracted = false;
        IsDragged = false;
        BurnedOut = false;
    }

    public void Dragged()
    {
        IsDragged = true;
        Resting = false;
        WorkingMultiplier = 1.0f;
        Distracted = false;
        BurnedOut = false;
    }

    private void OnEnable()
    {
        Logic.OnPhaseChanged += HandlePhaseChanged;
        if (Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.Preparation && !IsDragged &&
            currentState != StudentState.DroppedOut && currentState != StudentState.Graduated)
        {
            Rest();
        }
    }

    private void OnDisable()
    {
        Logic.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(PartialPhase phase)
    {
        if (currentState == StudentState.DroppedOut || currentState == StudentState.Graduated || IsDragged)
            return;

        if (phase == PartialPhase.Preparation)
        {
            Rest();
        }
        else if (phase == PartialPhase.InClass)
        {
            if (currentState == StudentState.Working) Working();
            else if (currentState == StudentState.Flow) { Working(); WorkingMultiplier = 1.5f; }
            else if (currentState == StudentState.Resting) Rest();
            else if (currentState == StudentState.Distracted) { Working(); Distracted = true; }
            else if (currentState == StudentState.Burnout) { Working(); BurnedOut = true; }
        }
    }

    private void Rest()
    {
        Resting = true;
        WorkingMultiplier = 1.0f;
        Distracted = false;
        IsDragged = false;
        BurnedOut = false;
    }

    public override void ChangeState(StudentState newState){
        StudentState currState = currentState;
        base.ChangeState(newState); 
        studentVFX.DeactivateAllParticles();
        
        switch (newState)
        {
            case StudentState.Working:
                if (Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.Preparation)
                    Rest();
                else
                    Working();
                if (currState == StudentState.Distracted) Grounded();
                break;
            case StudentState.Flow:
                WorkingMultiplier = 1.5f;
                studentVFX.ActivateFlow();
                //TutorialManager.Instance.ReportTrigger(TutorialTrigger.StudentFlow);
                break;
            case StudentState.Burnout:
                Working();
                BurnedOut = true;
                studentVFX.ActivateFire();
                break;
            case StudentState.Resting:
                //Working();
                Resting = true;
                studentVFX.ActivateRecover();
                break;
            case StudentState.DroppedOut:
                Working();
                Failed = true;
                break;
            case StudentState.Distracted:
                Working();
                Distracted = true;
                break;
            case StudentState.Finished:
                Working();
                PartialPassed();    
                studentVFX.ActivateFinished();
                break;
            case StudentState.Graduated:
                Working();
                Victory = true;
                break;
            default:
                Working();
                break;
        }
   
        // Evitamos mandar señal doble al Manager
        if (SpatialManager.Instance != null && !suppressManagerUpdate) 
        {
            SpatialManager.Instance.UpdateSpatialEffects(false);
        }
    }

    protected override void HandleStateLogic()
    {
        base.HandleStateLogic();
        if (stressBar != null && learningBar != null)
        {
            stressBar.fillAmount = stressLevel / maxStress;
            learningBar.fillAmount = LearningProgressNormalized;
        }
    }

    public override void OnBeginDrag(PointerEventData eventData)  { 
        // En clase, mover un alumno puede ser bloqueado por el Boss "Sillas Atornilladas" o costar Energía
        if (Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.InClass)
        {
            if (RoguelikeManager.Instance != null && RoguelikeManager.Instance.IsSeatMoveBlockedByBoss())
            {
                ShowFloatingText("Sillas Atornilladas!", Color.red);
                return;
            }
            if (!Logic.Instance.CanSpendEnergy(Logic.Instance.seatMoveInClassEnergyCost))
            {
                ShowFloatingText("¡Sin Energía! [ENERGY]", Color.yellow);
                return;
            }
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("Student_PickUp", this.gameObject);
        originalPosition = transform.position; 
        lastState = currentState;
        Dragged();
        FindAnyObjectByType<DragSynergyWeb>()?.StartDragging(this);
        
        dragPlane = new Plane(Vector3.up, transform.position);

        Ray camRay = Camera.main.ScreenPointToRay(eventData.position);
        if (dragPlane.Raycast(camRay, out float distance))
        {
            dragOffset = transform.position - camRay.GetPoint(distance);
        }

        if (SpatialManager.Instance != null) {
            SpatialManager.Instance.UpdateSpatialEffects(false);
        }
    }
    
    public override void OnDrag(PointerEventData eventData) {
        if (IsDragged) {
            Ray camRay = Camera.main.ScreenPointToRay(eventData.position);
            if (dragPlane.Raycast(camRay, out float distance))
            {
                transform.position = camRay.GetPoint(distance) + dragOffset + (Vector3.up * alturaDeVuelo);
            }
        }
    }

    public override void OnEndDrag(PointerEventData eventData) {
        if (!IsDragged) return;

        IsDragged = false; 
        bool dragExitoso = false;
        float snapRadius = 3f; 
        var todasLasSillas = Seat.AllSeats;        
        Seat sillaMasCercana = null;
        float distanciaMinima = float.MaxValue;
        
        FindAnyObjectByType<DragSynergyWeb>()?.StopDragging();

        foreach (Seat silla in todasLasSillas)
        {
            Vector3 posicionPlanaAlumno = new Vector3(transform.position.x, 0, transform.position.z);
            Vector3 posicionPlanaSilla = new Vector3(silla.transform.position.x, 0, silla.transform.position.z);

            float distancia = Vector3.Distance(posicionPlanaAlumno, posicionPlanaSilla);
            
            if (distancia < distanciaMinima && distancia <= snapRadius)
            {
                distanciaMinima = distancia;
                sillaMasCercana = silla;
            }
        }

        if (sillaMasCercana != null)
        {
            if (sillaMasCercana.currentStudent != null && sillaMasCercana.currentStudent != this)
            {
                Seat miSillaVieja = this.currentSeat;
                Seat suSillaVieja = sillaMasCercana;
                Student elOtroAlumno = sillaMasCercana.currentStudent;

                if (miSillaVieja != null)
                {
                    suSillaVieja.AssignStudent(this);
                    miSillaVieja.AssignStudent(elOtroAlumno);
                    
                    if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("Student_Change_Seats", this.gameObject); 
                    TutorialManager.Instance?.ReportTrigger(TutorialTrigger.SeatChanged);

                    dragExitoso = true;
                }
            }
            else if (sillaMasCercana.currentStudent == null)
            {
                Seat miSillaVieja = this.currentSeat;
                if (miSillaVieja != null) miSillaVieja.currentStudent = null; 

                sillaMasCercana.AssignStudent(this); 
                
                if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("Student_Drop"); 
                TutorialManager.Instance?.ReportTrigger(TutorialTrigger.SeatChanged);
                dragExitoso = true;
            }
        }

        if (dragExitoso && Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.InClass)
        {
            Logic.Instance.TrySpendEnergy(Logic.Instance.seatMoveInClassEnergyCost);
        }

        // Guardar estado previo para feedback visual al soltar en buena/mala posición
        float previousScore = GetEffectiveTotalLearningMultiplier() - GetTotalStressMultiplier();
        bool wasBullySupervised = SpatialManager.Instance != null && SpatialManager.Instance.IsBullySupervised(this, originalPosition.z);

        suppressManagerUpdate = true;
        
        if (dragExitoso) 
        {
            ChangeState(lastState); 
        }
        else 
        {
            if (currentSeat != null) transform.position = currentSeat.transform.position;
            else transform.position = originalPosition;
            if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("Student_Drop");
            ChangeState(lastState); 
        }
        
        suppressManagerUpdate = false; 

        if (SpatialManager.Instance != null) 
        {
            SpatialManager.Instance.UpdateSpatialEffects(true); 
        }

        if (dragExitoso)
        {
            float newScore = GetEffectiveTotalLearningMultiplier() - GetTotalStressMultiplier();
            bool nowBullySupervised = SpatialManager.Instance != null && SpatialManager.Instance.IsBullySupervised(this);

            if (!wasBullySupervised && nowBullySupervised)
            {
                PlayPlacementPop(true);
                ShowFloatingText("Bully vigilado!", Color.green);
                if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject, 1.25f);
            }
            else if (newScore > previousScore + 0.08f)
            {
                PlayPlacementPop(true);
                float pitch = 1.0f + Mathf.Clamp((GetEffectiveTotalLearningMultiplier() - 1f) * 0.25f, 0f, 0.55f);
                if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject, pitch);
                ShowFloatingText("Buena posicion!", Color.green);

                if (SpatialManager.Instance != null &&
                    SpatialManager.Instance.neighborGraph.TryGetValue(this, out var neighbors))
                {
                    foreach (Student nb in neighbors)
                    {
                        if (nb is Student3D nb3d && nb3d != this) nb3d.PlayPlacementPop(true);
                    }
                }
            }
            else if (newScore < previousScore - 0.15f)
            {
                PlayPlacementPop(false);
                ShowFloatingText("Mala combinacion!", Color.red);
            }
            else
            {
                PlayPlacementPop(true);
            }
        }
    }

    public void SetSpatialPosture(float moodScore, bool badZone, bool badSynergy, Vector3 avgBadNeighborPos, bool hasBadNeighbor)
    {
        spatialPosture?.SetSpatialState(moodScore, badZone, badSynergy, avgBadNeighborPos, hasBadNeighbor);
    }

    public void PlayNagSlapReaction()
    {
        if (spatialPosture != null && spatialPosture.HasVisualRoot)
        {
            spatialPosture.TriggerNagSlap();
        }
        else
        {
            PlayPlacementPop(false);
        }
    }

    public void PlaySynergyReaction(bool isPositive, Vector3? otherWorldPos = null)
    {
        if (spatialPosture != null && spatialPosture.HasVisualRoot)
        {
            spatialPosture.TriggerReaction(isPositive, otherWorldPos);
        }
        else
        {
            PlayPlacementPop(isPositive);
        }
    }

    public void PlayPlacementPop(bool isPositive = true)
    {
        if (spatialPosture != null && spatialPosture.HasVisualRoot)
        {
            spatialPosture.TriggerReaction(isPositive);
            return;
        }
        if (popCoroutine != null) StopCoroutine(popCoroutine);
        popCoroutine = StartCoroutine(PlacementPopRoutine(isPositive));
    }

    private System.Collections.IEnumerator PlacementPopRoutine(bool isPositive)
    {
        float duration = 0.24f;
        float elapsed = 0f;
        float xStretch = isPositive ? 1.26f : 1.16f;
        float ySquash = isPositive ? 0.74f : 0.86f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float bounce = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t);
            float sx = Mathf.Lerp(1f, xStretch, Mathf.Max(0f, -bounce) + (t < 0.25f ? (1f - t / 0.25f) : 0f));
            float sy = Mathf.Lerp(1f, ySquash, Mathf.Max(0f, -bounce) + (t < 0.25f ? (1f - t / 0.25f) : 0f));
            if (t >= 0.25f)
            {
                float over = Mathf.Sin(((t - 0.25f) / 0.75f) * Mathf.PI) * (1f - t) * 0.28f;
                sx = 1f - over * 0.5f;
                sy = 1f + over;
            }
            transform.localScale = new Vector3(baseLocalScale.x * sx, baseLocalScale.y * sy, baseLocalScale.z * sx);
            yield return null;
        }

        transform.localScale = baseLocalScale;
        popCoroutine = null;
    }
}