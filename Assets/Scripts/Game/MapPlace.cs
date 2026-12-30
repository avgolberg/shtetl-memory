using System.Threading.Tasks;
using Unity.Cinemachine;
using UnityEngine;

//A place on the town map. Sits next to the Location; the map lets the player go to any place already visited.
public class MapPlace : MonoBehaviour
{
    public string title;
    public string pin; //Resources/Story/UI/pin_<pin>
    public Vector2 mapPosition; //On the 1500 x 860 map, from its top left
    public Transform arrival;
    public string[] interiors; //IDs of the rooms entered from here ("you are here" while inside)

    public Location Location => GetComponent<Location>();

    public async Task Go()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        await MapTransition.Travel(player, Location, arrival, FindFirstObjectByType<CinemachineConfiner2D>());
    }
}
