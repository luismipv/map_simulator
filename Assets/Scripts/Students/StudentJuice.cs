using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StudentJuice : MonoBehaviour
{
    private Student3D studentCore;

    [Header("Visuales")]
    public Image statusImageParent;
    public Image statusBackgroundContainer;
    public Image statusIconImage;
    public Image learningBarImage;
    public Image stressBarImage;
    public Image warningImage;

    [Space(10)]

    public Color restingColor = Color.green;
    public Color workingColor = Color.white;
    public Color flowColor = Color.cyan;
    public Color burnoutColor = Color.red;
    public Color droppedOutColor = Color.gray;
    public Color distractedColor = new Color(1f, 0.5f, 0f);
    public Color finishedColor = Color.gold;
    public Color hoverColor = Color.yellow;

    [Header("Icons")]
    public Sprite restingIcon;
    public Sprite workingIcon;
    public Sprite flowIcon;
    public Sprite burnoutIcon;
    public Sprite droppedOutIcon;
    public Sprite distractedIcon;
    public Sprite finishedIcon;

    [Header("Shake Effect")]
    public float burnoutWarningThreshold = 85f; 
    public float shakeIntensity = 0.02f;           
    
    private Vector3 originalPosition;           
    private bool isShaking = false;             
    private Color colorOriginalDeEstado; 
    private bool isHovered = false;
    private Coroutine activeFlashCoroutine;

    private void Start()
    {
        if (warningImage != null) warningImage.enabled = false;
    }

    private void Awake()
    {
        studentCore = GetComponent<Student3D>();
        if (statusImageParent == null) statusImageParent = GetComponentInChildren<Image>(true);
        if (statusImageParent != null)
        {
            originalPosition = statusImageParent.transform.localPosition; 
        }
    }

    private void OnEnable()
    {
        if (studentCore == null) return;
        studentCore.OnStateChanged += UpdateColor;
        studentCore.OnHoverChanged += HandleHover;
    }

    private void OnDisable()
    {
        if (studentCore == null) return;
        studentCore.OnStateChanged -= UpdateColor;
        studentCore.OnHoverChanged -= HandleHover;
    }

    private void FixedUpdate()
    {
        if (studentCore == null) return;
        HandleShakeEffect(studentCore.stressLevel, studentCore.currentState);
    }

    private void UpdateColor(StudentState newState)
    {
        if (newState == StudentState.Graduated)
        {
            if (statusImageParent != null) statusImageParent.enabled = false;
            if (statusIconImage != null) statusIconImage.color = finishedColor;
            return;
        }

        Sprite targetSprite = null;
        switch (newState)
        {
            case StudentState.Resting:
                colorOriginalDeEstado = restingColor;
                targetSprite = restingIcon;
                if (warningImage != null) warningImage.enabled = false;
                break;
            case StudentState.Working:
                colorOriginalDeEstado = workingColor;
                targetSprite = workingIcon;
                break;
            case StudentState.Flow:
                colorOriginalDeEstado = flowColor;
                targetSprite = flowIcon;
                break;
            case StudentState.Burnout:
                colorOriginalDeEstado = burnoutColor;
                targetSprite = burnoutIcon;
                break;
            case StudentState.DroppedOut:
                colorOriginalDeEstado = droppedOutColor;
                targetSprite = droppedOutIcon;
                break;
            case StudentState.Distracted:
                colorOriginalDeEstado = distractedColor;
                targetSprite = distractedIcon;
                break;
            case StudentState.Finished:
                colorOriginalDeEstado = finishedColor;
                targetSprite = finishedIcon;
                break;
        }

        if (statusIconImage != null)
        {
            if (targetSprite != null) statusIconImage.sprite = targetSprite;
            statusIconImage.color = colorOriginalDeEstado;
        }

        if (statusImageParent != null)
        {
            if (newState == StudentState.Distracted || newState == StudentState.Burnout)
                statusImageParent.color = colorOriginalDeEstado;
            else
                statusImageParent.color = Color.white;
        }
    }

    private void HandleHover(bool hovering)
    {
        isHovered = hovering;
        if (statusBackgroundContainer != null)
        {
            statusBackgroundContainer.color = hovering ? hoverColor : Color.white;
        }
    }

    private void HandleShakeEffect(float currentStress, StudentState state)
    {
        StudentVFX vfx = studentCore != null ? studentCore.GetStudentVFX() : null;

        if (currentStress >= burnoutWarningThreshold && 
            state != StudentState.Burnout && 
            state != StudentState.DroppedOut && 
            state != StudentState.Graduated && 
            state != StudentState.Resting)
        {
            if (!isShaking)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PostEvent("Student_About_To_BurnOut", this.gameObject);
                
                if (activeFlashCoroutine != null) StopCoroutine(activeFlashCoroutine);
                if (warningImage != null) activeFlashCoroutine = StartCoroutine(FlashCoroutine(warningImage)); 
                
                if (vfx != null) vfx.ActivateSmoke();
                TutorialManager.Instance?.ReportTrigger(TutorialTrigger.StudentAboutToBurnout);
            }
            isShaking = true;
            if (statusImageParent != null)
            {
                statusImageParent.transform.localPosition = originalPosition + (Vector3)(UnityEngine.Random.insideUnitCircle * shakeIntensity);
            }
        }
        else if (isShaking)
        {
            if (statusImageParent != null) statusImageParent.transform.localPosition = originalPosition;
            isShaking = false;
            if (vfx != null) vfx.DeactivateSmoke();
            
            if (activeFlashCoroutine != null)
            {
                StopCoroutine(activeFlashCoroutine);
                activeFlashCoroutine = null;
            }
            
            if (warningImage != null) warningImage.enabled = false; 
        }
    }
    
    private IEnumerator FlashCoroutine(Image warningImg)
    {
        if (warningImg == null) yield break;

        while (studentCore != null && studentCore.currentState == StudentState.Working)
        {
            warningImg.enabled = true;
            yield return new WaitForSeconds(0.5f);
            
            if (studentCore == null || studentCore.currentState != StudentState.Working) break;

            warningImg.enabled = false;
            yield return new WaitForSeconds(0.1f);
        }

        warningImg.enabled = false;
    }
}
