using UnityEngine;
using LC.Systems;
using LC.Data;
using System;

namespace LC.Character
{
    [CreateAssetMenu(fileName = "New Student", menuName = "LC/Student")]
    public class Student : ScriptableObject
    {
        public string studentName;
        public Sprite portrait;

        public string futureJob
        {
            get
            {
                float maxStat = Mathf.Max(strength, intelligence, cooking);
                
                // 스탯이 모두 동일하거나 기본 상태인 경우 견습생으로 취급
                if (Mathf.Approximately(strength, intelligence) && Mathf.Approximately(intelligence, cooking))
                {
                    return "Apprentice";
                }

                if (maxStat == strength) return "Knight";
                if (maxStat == cooking) return "Chef";
                if (maxStat == intelligence) return "Scholar";

                return "Apprentice";
            }
        }
        
        [Header("Stats")]
        public int level = 1;
        public float health = 100f;
        public float mana = 100f;
        
        [Header("Growth Stats")]
        public float stamina = 100f;
        public float strength = 10f;
        public float intelligence = 10f;
        public float cooking = 10f;

        [Header("Schedule")]
        public DaySchedule[] currentSchedule = new DaySchedule[7];
        public DaySchedule[] nextWeekSchedule = new DaySchedule[7];

        [Header("State (Runtime Only)")]
        [System.NonSerialized] public string previousLocationName = "기숙사";

        public void Initialize()
        {
            for (int i = 0; i < currentSchedule.Length; i++)
            {
                if (currentSchedule[i] == null) currentSchedule[i] = new DaySchedule();
            }
            for (int i = 0; i < nextWeekSchedule.Length; i++)
            {
                if (nextWeekSchedule[i] == null) nextWeekSchedule[i] = new DaySchedule();
            }

        }

        public float GetStat(string statName)
        {
            switch (statName.ToLower())
            {
                case "strength": return strength;
                case "intelligence": return intelligence;
                case "cooking": return cooking;
                case "stamina": return stamina;
                case "health": return health;
                case "mana": return mana;
                default: return 0f;
            }
        }

        public void AddStat(string statName, float amount)
        {
            switch (statName.ToLower())
            {
                case "strength": strength += amount; break;
                case "intelligence": intelligence += amount; break;
                case "cooking": cooking += amount; break;
                case "stamina": stamina = Mathf.Clamp(stamina + amount, 0f, 100f); break;
                case "health": health += amount; break;
                case "mana": mana += amount; break;
            }
        }
    }
}
