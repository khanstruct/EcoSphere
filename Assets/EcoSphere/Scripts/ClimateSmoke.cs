using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    // Run with ClimateModifierTools.Smoke and -climateSmoke (DEV mode). A world carrying Far From the Sun shows it on setup,
    // plays on a planet that uses the far climate, and saves a colder completion than the same world without it.
    public sealed class ClimateSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-climateSmoke"))new GameObject("Climate checks").AddComponent<ClimateSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Climate: "+message);}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var far=(ClimateModifierDefinition)WorldCatalog.Current.Modifier("far-from-sun");
            var record=WorldLevels.Get(1,3);record.modifiers.Remove("close-to-sun");if(!record.modifiers.Contains(far.id))record.modifiers.Add(far.id);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            Expect(GameObject.Find(far.id),"setup must list Far From the Sun");
            var prep=FindAnyObjectByType<LevelPrepView>();foreach(int id in new[]{SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water})prep.AddSphere(id);
            Expect(prep.Begin.interactable,"setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;yield return null;
            var surface=FindAnyObjectByType<PlanetSurface>();
            Expect(Mathf.Approximately(surface.Climate.Heating,far.heating) && Mathf.Approximately(surface.Climate.Cooling,far.cooling),"the gameplay planet must use the far climate");
            var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Fire]=900;
            surface.ApplyComposition(totals);float live=surface.Stats.Temperature;
            float neutral=PlanetStatCalculator.Evaluate(totals).Temperature;
            Expect(live<neutral,"heat must build more slowly on the live planet far from the sun ("+live+" vs "+neutral+")");
            var completed=GameServices.Progress.Complete(1,3,-.02f,0,null,totals).world;
            Expect(Mathf.Approximately(completed.planetStats.Temperature,live),"the saved completion must use the same far climate ("+completed.planetStats.Temperature+" vs "+live+")");
            Debug.Log($"ECOSPHERE_CLIMATE_PASSED: setup lists Far From the Sun; Fire heats to {live:0.00} far from the sun vs {neutral:0.00}, live and saved alike");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
