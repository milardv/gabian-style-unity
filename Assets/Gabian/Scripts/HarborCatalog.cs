using UnityEngine;
namespace GabianStyle {
[System.Serializable]public class HarborModel {public string id,label;public GameObject prefab,marinaPrefab;public float length,width,draft,waterlineOffset;public bool large;public float pilotSpeed;public float PilotSpeed=>pilotSpeed>0?pilotSpeed:DefaultPilotSpeed(id);
 public bool HasMotor=>id=="bateau-riva-boat"||id=="frioul-if-express"||id=="vedette-calanques"||id=="ferry-boat"||id=="vedette-plaisance"||id=="boat"||id=="fishing-boat"||id=="boat-fishing"||id=="tow-boat"||id=="titanic"||id=="type-054a-class-frigate";
 public bool HasAdjustableDrive=>HasMotor&&!large&&length<=18;
 public bool CanPlane=>HasMotor&&!large&&PilotSpeed>=12;
 public static float DefaultPilotSpeed(string model){switch(model){case "bateau-riva-boat":return 20;case "type-054a-class-frigate":return 15;case "titanic":return 11;case "boat-fishing":return 7;case "tow-boat":return 6;case "boat-a":return 6.5f;case "boat-03b":case "boat-4d":case "historic-sloop":return 5;case "boat":case "fishing-boat":return 4.5f;case "viking-drakkar-long-boat-low-poly":return 3.5f;case "rowing-boat":return 2;default:return 5;}}}
public class HarborCatalog:ScriptableObject {public HarborModel[] models;}
[System.Serializable]public class MarinePoint {public float x,z;}
[System.Serializable]public class MarineTrip {public string id,model,port;public float speed,phase,pause;public MarinePoint[] points;}
[System.Serializable]public class MarineBerth {public string id,model,port;public float x,z,heading;}
[System.Serializable]public class MarinePontoon {public string port,road;public float ax,az,bx,bz,width;public bool access;}
[System.Serializable]public class MarinePlan {public MarineBerth[] berths;public MarineTrip[] trips;public MarinePontoon[] pontoons;}
}
