using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Survival;

namespace Afterfall.Medical
{
    /// <summary>
    /// Expanded medical controller covering cuts/bleeding, fractures, infections, burns, poisoning, and radiation sickness.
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

        public static string GetRecommendedTreatmentPtBr(MedicalCondition condition)
        {
            if ((condition & MedicalCondition.Bleeding) != 0) return "Use Bandagem";
            if ((condition & MedicalCondition.Fracture) != 0) return "Use Tala Improvisada";
            if ((condition & MedicalCondition.Infected) != 0) return "Use Antibióticos";
            if ((condition & MedicalCondition.Burn) != 0) return "Use Pomada para Queimaduras";
            if ((condition & MedicalCondition.RadiationSickness) != 0) return "Use Pílula Anti-Rad";
            if ((condition & MedicalCondition.Hypothermia) != 0) return "Aproxime-se de uma Fogueira";
            if ((condition & MedicalCondition.Dehydrated) != 0) return "Beba Água Limpa";
            return string.Empty;
        }
    }
}
