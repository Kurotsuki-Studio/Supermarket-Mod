using System.Reflection;
using HarmonyLib;
using SupermarketTogetherKacker.menu;
using UnityEngine;
using UnityEngine.AI;

namespace SupermarketTogetherKacker.Patches
{
    [HarmonyPatch(typeof(NPC_Info), "FixedUpdate")]
    public class EmployeeFixedUpdateSpeedPatch
    {
        private static readonly FieldInfo agentField = typeof(NPC_Info).GetField(
            "thisAgent", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo animField = typeof(NPC_Info).GetField(
            "npcAnimator", BindingFlags.NonPublic | BindingFlags.Instance);

        static void Postfix(NPC_Info __instance)
        {
            if (__instance == null || !__instance.isEmployee) return;
            if (!CoolGUI.customEmployeeSpeed) return;

            NavMeshAgent agent = agentField != null ? agentField.GetValue(__instance) as NavMeshAgent : __instance.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.speed = 3.5f * CoolGUI.employeeSpeedMult;
                agent.acceleration = 12f * CoolGUI.employeeSpeedMult;
            }
            Animator anim = animField != null ? animField.GetValue(__instance) as Animator : null;
            if (anim != null)
            {
                anim.speed = Mathf.Min(CoolGUI.employeeSpeedMult, 4f);
            }
        }
    }

    [HarmonyPatch(typeof(NPC_Info), "StartWaitState")]
    public class EmployeeWaitSpeedPatch
    {
        static void Prefix(NPC_Info __instance, ref float TimeToWait)
        {
            if (__instance != null && __instance.isEmployee && CoolGUI.customEmployeeSpeed && CoolGUI.employeeSpeedMult > 1.01f)
            {
                TimeToWait = Mathf.Max(0.05f, TimeToWait / CoolGUI.employeeSpeedMult);
            }
        }
    }
}
