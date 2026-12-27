using UnityEngine;

public class UIManager : MonoBehaviour
{

    public Panel[] panels;

    public GameObject mainCamera;

    public static UIManager instance;
    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    public void CloseAllPanel()
    {
        foreach (var panel in panels)
        {
            panel.Close();
        }
        // the report of an expedition is not a Panel: it goes away when another menu opens
        if (LootPanel.instance != null) LootPanel.instance.ClosePanel();
        // neither is the drawer of the chests, which is in front of the panels
        if (ChestDrawer.instance != null) ChestDrawer.instance.Hide();
    }

    public void setCameraPosition(int position)
    {
        mainCamera.GetComponent<CameraMovement>().currentPosition = position;
    }
}
