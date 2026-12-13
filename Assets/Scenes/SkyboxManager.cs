using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkyboxManager : MonoBehaviour
{
    public Material SkyRezChaussee;
    public Material Sky1erEtage;
    public Material SkyMachine;
    public Material SkyAutoma;
    public Material Skyadministration;
    public Material Skyhwawei;
    public Material SkyDxENSAM;
    public Material SkySalleVR;
    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void ChangeToRezchaussee()
    {
        RenderSettings.skybox = SkyRezChaussee;
    }
    public void ChangeTo1etage()
    {
        RenderSettings.skybox = Sky1erEtage;
    }
    public void ChangeToMachine()
    {
        RenderSettings.skybox = SkyMachine;
    }
    public void ChangeToAutomatisme()
    {
        RenderSettings.skybox = SkyAutoma;
    }
    public void ChangeToadministration()
    {
        RenderSettings.skybox = Skyadministration;
    }
    public void ChangeTohwawei()
    {
        RenderSettings.skybox = Skyhwawei;
    }
    public void ChangeToDxENSAM()
    {
        RenderSettings.skybox = SkyDxENSAM;
    }
    public void ChangeToSalleVR()
    {
        RenderSettings.skybox = SkySalleVR;
    }
}