using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Survival;

namespace Afterfall.Medical
{
    /// <summary>
    /// Bridges SurvivalModel medical conditions to human-readable status labels and treatment helpers.
    /// </summary>
    public sealed class MedicalSystem : MonoBehaviour
    {
        [SerializeField] private SurvivalController survivalController;

        public void SetSurvivalController(SurvivalController controller)
        {
            survivalController = controller;
        }

        public void InflictCondition(MedicalCondition condition)
        {
            if (survivalController == null) return;
            survivalController.Model.SetCondition(condition, true);
            survivalController.BroadcastSnapshot();
        }

        public void TreatCondition(MedicalCondition condition)
        {
            if (survivalController == null) return;
            survivalController.Model.SetCondition(condition, false);
            survivalController.BroadcastSnapshot();
        }

        public static List<string> FormatConditionsPtBr(MedicalCondition conditions)
        {
            var list = new List<string>();
            if (conditions == MedicalCondition.None) return list;

            if ((conditions & MedicalCondition.Bleeding) != 0) list.Add("Hemorragia");
            if ((conditions & MedicalCondition.Infected) != 0) list.Add("Infecção");
            if ((conditions & MedicalCondition.Poisoned) != 0) list.Add("Intoxicação");
            if ((conditions & MedicalCondition.Hypothermia) != 0) list.Add("Hipotermia");
            if ((conditions & MedicalCondition.Hyperthermia) != 0) list.Add("Hipertermia");
            if ((conditions & MedicalCondition.Dehydrated) != 0) list.Add("Desidratação");
            if ((conditions & MedicalCondition.RadiationSickness) != 0) list.Add("Radiação");
            if ((conditions & MedicalCondition.Fracture) != 0) list.Add("Fratura");
            if ((conditions & MedicalCondition.Burn) != 0) list.Add("Queimadura");
            return list;
        }
    }
}
