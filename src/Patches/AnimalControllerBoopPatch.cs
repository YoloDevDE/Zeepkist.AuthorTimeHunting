using AuthorTimeHunting.Service;
using HarmonyLib;
using UnityEngine;

namespace AuthorTimeHunting.Patches;

/// <summary>Tells when the soapbox drives into a cat, by the same layer the game makes the cat jump for.</summary>
[HarmonyPatch(typeof(AnimalController), nameof(AnimalController.Boop))]
public class AnimalControllerBoopPatch
{
	private const string _soapboxLayer = "Soapbox";

	private static void Postfix(Collision collision)
	{
		if (collision.contactCount == 0)
		{
			return;
		}

		if (collision.GetContact(0).otherCollider.gameObject.layer != LayerMask.NameToLayer(_soapboxLayer))
		{
			return;
		}

		GameCats.ReportHit();
	}
}
