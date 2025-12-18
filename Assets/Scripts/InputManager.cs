using Oculus.Interaction;
using Oculus.Interaction.Input;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using Newtonsoft.Json;

public class InputManager : Singleton<InputManager>
{
    private static InputManager instance;

    [SerializeField]
    private GameObject m_LeftController;
    [SerializeField]
    private GameObject m_RightController;
    [SerializeField]
    private GameObject m_LeftAnchor;
    [SerializeField]
    private GameObject m_RightAnchor;
    [SerializeField]
    private GameObject m_LeftHand;
    [SerializeField]
    private GameObject m_RightHand;
    [SerializeField]
    private GameObject m_LeftControllerRay;
    [SerializeField]
    private GameObject m_RightControllerRay;
    private Handedness m_GrabHandedness;
    [SerializeField]
    private RayInteractor m_PeepholeRay;
    [SerializeField]
    private Grabbable m_PeepholeGrabble;
    [SerializeField]
    private OneGrabTranslateTransformer m_OneGrabTranslateTransformer;
    [SerializeField]
    private OneGrabFreeRotateTransformer m_OneGrabFreeRotateTransformer;

    [SerializeField]
    private GameObject m_OrginalLeftControllerRay;
    [SerializeField]
    private GameObject m_OriginalRightControllerRay;

    [SerializeField]
    private InfoLogger m_PeepholeLogger;

    private bool isGrabbed = false;
    private bool isPressed = false;
    private bool isPointed = false;


    // Start is called before the first frame update
    void Start()
    {
        m_LeftControllerRay.SetActive(false);
        m_RightControllerRay.SetActive(false);
        m_GrabHandedness = Handedness.None;
    }

    // Update is called once per frame
    void Update()
    {
        if (isGrabbed)
        {
            if (m_GrabHandedness == Handedness.Left)
            {
                if (OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger) > 0f && !isPressed) {

                    m_PeepholeLogger.onDevicePressed();
                    if (!isPointed)
                    {
                        Dictionary<string, string> data = new Dictionary<string, string>();
                        data["event"] = "miss";
                        AudioPlayer._instance.PlayNotificationSound("miss");
                        string dataJson = JsonConvert.SerializeObject(data);
                        string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                        Logger._instance.LogTargetEvents(input);
                        StudyManager._instance.UpdateErrorTrialsinBlock();
                    }
                    isPressed = true;
                } else if (OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger) == 0f && isPressed)
                {
                    m_PeepholeLogger.onDeviceUnPressed();
                    isPressed = false;
                }
            } else if (m_GrabHandedness == Handedness.Right)
            {
                if (OVRInput.Get(OVRInput.Axis1D.SecondaryIndexTrigger) > 0f && !isPressed)
                {
                    m_PeepholeLogger.onDevicePressed();
                    if (!isPointed)
                    {
                        Dictionary<string, string> data = new Dictionary<string, string>();
                        data["event"] = "miss";
                        AudioPlayer._instance.PlayNotificationSound("miss");
                        string dataJson = JsonConvert.SerializeObject(data);
                        string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                        Logger._instance.LogTargetEvents(input);
                        StudyManager._instance.UpdateErrorTrialsinBlock();
                    }
                    isPressed = true;
                }
                else if (OVRInput.Get(OVRInput.Axis1D.SecondaryIndexTrigger) == 0f && isPressed)
                {
                    m_PeepholeLogger.onDeviceUnPressed();
                    isPressed = false;
                }
            }
        }
    }

    public void EnablePointed()
    {
        isPointed = true;
    }

    public void DisablePointed()
    {
        isPointed = false;
    }

    public void ChangeControllerStatus(Handedness handedness, bool status)
    {
        if (handedness == Handedness.Left)
        {
            m_LeftController.SetActive(status);
            m_LeftAnchor.SetActive(status);
        } else if (handedness == Handedness.Right)
        {
            m_RightAnchor.SetActive(status);
            m_RightController.SetActive(status);
        }
    }

    public void SetOriginalRayInteractors(bool status)
    {
        m_OrginalLeftControllerRay.SetActive(status);
        m_OriginalRightControllerRay.SetActive(status);
    }

    public void EnableControllerRay(GrabInteractor grabber) 
    {
        if (StudyManager._instance.m_Selection == Configs.SELECTION.COUPLED)
        {
            // Make sure grabber grabs the correct peephole device
            if (grabber.HasInteractable && grabber.Interactable != null && grabber.Interactable.name == "Peephole Device" && m_GrabHandedness == Handedness.None)
            {
                if (grabber.gameObject.TryGetComponent<ControllerRef>(out var controller))
                {
                    if (controller.Handedness == Handedness.Left)
                    {
                        m_LeftControllerRay.SetActive(true);
                        if (!m_PeepholeRay.enabled) m_PeepholeRay.enabled = true;
                        m_PeepholeRay.InjectSelector(m_LeftControllerRay.GetComponentInChildren<ControllerSelector>());
                        m_GrabHandedness = Handedness.Left;
                    }
                    else
                    {
                        m_RightControllerRay.SetActive(true);
                        if (!m_PeepholeRay.enabled) m_PeepholeRay.enabled = true;
                        m_PeepholeRay.InjectSelector(m_RightControllerRay.GetComponentInChildren<ControllerSelector>());
                        m_GrabHandedness = Handedness.Right;
                    }

                    isGrabbed = true;
                }
            }
        } else
        {
            if (m_PeepholeRay.enabled) m_PeepholeRay.enabled = false;
        }
    }

    public void DisableControllerRay()
    {
        if (StudyManager._instance.currentSelection == Configs.SELECTION.COUPLED)
        {
            if (m_GrabHandedness == Handedness.Left)
            {
                m_PeepholeRay.enabled = false;
                m_LeftControllerRay.SetActive(false);
            }
            else if (m_GrabHandedness == Handedness.Right)
            {
                m_PeepholeRay.enabled = false;
                m_RightControllerRay.SetActive(false);
            }
            m_GrabHandedness = Handedness.None;

            isGrabbed = false;
        }
    }

    private void InitGrabbleConstraints()
    {
        m_OneGrabTranslateTransformer.Constraints.MinX.Constrain = false;
        m_OneGrabTranslateTransformer.Constraints.MaxX.Constrain = false;
        m_OneGrabTranslateTransformer.Constraints.MinY.Constrain = false;
        m_OneGrabTranslateTransformer.Constraints.MaxY.Constrain = false;
        m_OneGrabTranslateTransformer.Constraints.MinZ.Constrain = false;
        m_OneGrabTranslateTransformer.Constraints.MaxZ.Constrain = false;

    }

    public void EnableManipulationConstraints()
    {
        //InitGrabbleConstraints();
        //if (StudyManager._instance.currentManipulation == Configs.MANIPULATION.SCROLL)
        //{
        //    m_OneGrabTranslateTransformer.Constraints.MinY.Constrain = true;
        //    m_OneGrabTranslateTransformer.Constraints.MinY.Value = 0;
        //    m_OneGrabTranslateTransformer.Constraints.MaxY.Constrain = true;
        //    m_OneGrabTranslateTransformer.Constraints.MinY.Value = 0;

        //    m_OneGrabTranslateTransformer.Initialize(m_PeepholeGrabble);
        //    m_PeepholeGrabble.InjectOptionalOneGrabTransformer(m_OneGrabTranslateTransformer);

        //} else if (StudyManager._instance.currentManipulation == Configs.MANIPULATION.SCALE)
        //{
        //    m_OneGrabTranslateTransformer.Constraints.MinX.Constrain = true;
        //    m_OneGrabTranslateTransformer.Constraints.MinX.Value = 0;
        //    m_OneGrabTranslateTransformer.Constraints.MaxX.Constrain = true;
        //    m_OneGrabTranslateTransformer.Constraints.MaxX.Value = 0;
        //    m_OneGrabTranslateTransformer.Constraints.MinZ.Constrain = true;
        //    m_OneGrabTranslateTransformer.Constraints.MinZ.Value = 0;
        //    m_OneGrabTranslateTransformer.Constraints.MaxZ.Constrain = true;
        //    m_OneGrabTranslateTransformer.Constraints.MaxZ.Value = 0;

        //    m_OneGrabTranslateTransformer.Initialize(m_PeepholeGrabble);
        //    m_PeepholeGrabble.InjectOptionalOneGrabTransformer(m_OneGrabTranslateTransformer);
        //} else if (StudyManager._instance.currentManipulation == Configs.MANIPULATION.TILT)
        //{

        //    m_OneGrabFreeRotateTransformer.Initialize(m_PeepholeGrabble);
        //    m_PeepholeGrabble.InjectOptionalOneGrabTransformer(m_OneGrabFreeRotateTransformer);

        //}
    }

    // For Decoupled-Selection methods, we need to have the skeleton data for hand tracking even when the controller presents
    private void GetDomHandSkeleton()
    {

    }
}
