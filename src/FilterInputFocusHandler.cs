using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class FilterInputBlocker
	{
		private static readonly HashSet<int> FocusedFields = new HashSet<int>();

		internal static void SetFocused(InputField field, bool focused)
		{
			if ((Object)(object)field == (Object)null)
				return;

			int id = field.GetInstanceID();
			if (focused)
			{
				if (FocusedFields.Add(id) && GUIManager.Instance != null)
					GUIManager.BlockInput(true);
				return;
			}

			if (FocusedFields.Remove(id) && FocusedFields.Count == 0 && GUIManager.Instance != null)
				GUIManager.BlockInput(false);
		}

		internal static void ReleaseAll()
		{
			bool wasBlocking = FocusedFields.Count > 0;
			FocusedFields.Clear();
			if (wasBlocking && GUIManager.Instance != null)
				GUIManager.BlockInput(false);
		}
	}

	internal sealed class FilterInputFocusHandler : MonoBehaviour, ISelectHandler, IDeselectHandler
	{
		private InputField _field;

		internal void Bind(InputField field)
		{
			_field = field;
		}

		public void OnSelect(BaseEventData eventData)
		{
			FilterInputBlocker.SetFocused(_field, true);
		}

		public void OnDeselect(BaseEventData eventData)
		{
			FilterInputBlocker.SetFocused(_field, false);
		}

		private void OnDisable()
		{
			FilterInputBlocker.SetFocused(_field, false);
		}
	}
}
