using UnityEngine;
using UnityEngine.UI;

public class ProvinceTabsUI : MonoBehaviour
{
  private Province CurrentProvince;

  [SerializeField] Toggle InfrastructureToggle;
  [SerializeField] Toggle DemographyToggle;

  [SerializeField] GameObject InfrastructureContent;
  [SerializeField] GameObject DemographyContent;

  private void Awake()
  {
    InfrastructureContent.SetActive(true);
    DemographyContent.SetActive(false);
  }

  public void Initialize(Province province)
  {
    CurrentProvince = province;
  }

  public void SwitchDisplayedContent()
  {
    InfrastructureContent.SetActive(InfrastructureToggle.isOn);
    DemographyContent.SetActive(DemographyToggle.isOn);
  }
}