using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

public class CraftersTriggerScript : MonoBehaviour
{
	public Transform goTarget;

	public Transform fleeTarget;

	public CraftersScript crafters;

	private static FieldInfo agentField;

	private static FieldInfo forceShowField;

	private static bool lookedUp;

	private static void LookupFields()
	{
		if (lookedUp)
		{
			return;
		}
		lookedUp = true;
		agentField = typeof(CraftersScript).GetField("agent", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		forceShowField = typeof(CraftersScript).GetField("forceShowTime", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
	}

	private static NavMeshAgent GetAgent(CraftersScript script)
	{
		LookupFields();
		if (script == null || agentField == null)
		{
			return null;
		}
		return agentField.GetValue(script) as NavMeshAgent;
	}

	private static void SetForceShowTime(CraftersScript script, float value)
	{
		LookupFields();
		if (script != null && forceShowField != null)
		{
			forceShowField.SetValue(script, value);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || other.tag != "Player" || goTarget == null || crafters == null || crafters.angry)
		{
			return;
		}
		NavMeshAgent agent = GetAgent(crafters);
		if (agent != null && agent.isActiveAndEnabled)
		{
			agent.SetDestination(goTarget.position);
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other == null || other.tag != "Player" || fleeTarget == null || crafters == null || crafters.angry)
		{
			return;
		}
		NavMeshAgent agent = GetAgent(crafters);
		if (agent != null && agent.isActiveAndEnabled)
		{
			agent.SetDestination(fleeTarget.position);
			SetForceShowTime(crafters, 3f);
		}
	}
}
