using HarmonyLib;
using SupermarketTogetherKacker.menu;

namespace SupermarketTogetherKacker.Patches
{
    [HarmonyPatch(typeof(GameData), "CmdAlterFunds")]
    public class MoneyMultiplierPatch
    {
        static void Prefix(ref float fundsToAdd)
        {
            if (fundsToAdd > 0f && CoolGUI.moneyMultiplier > 1.01f)
            {
                fundsToAdd *= CoolGUI.moneyMultiplier;
            }
        }
    }
}
