using TMPro;
using TownOfHost.Templates;
using UnityEngine;

namespace TownOfHost
{
    public static class EnterCode_AdvInfoManager
    {
        public static TextMeshPro Status;

        public static void Create(EnterCodeManager __instance, GameObject ModScreen)
        {
            if (Status.IsDestroyedOrNull())
            {
                Status = TMPTemplate.Create(
                    name: "Status",
                    text: "",
                    color: Color.white,
                    fontSize: 3f,
                    alignment: TextAlignmentOptions.Center,
                    parent: __instance.joinGamePassiveButton.transform.parent
                    );

                Status.transform.localPosition += new Vector3(-2f, 0f, 0f);
                Status.enabled = false;
                Status.gameObject.SetActive(false);
            }

        }
    }
}
