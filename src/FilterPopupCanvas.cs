using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class FilterPopupCanvas
	{
		internal static bool MoveToFrontCanvas(GameObject popup)
		{
			if ((Object)(object)popup == (Object)null ||
				(Object)(object)GUIManager.CustomGUIFront == (Object)null)
				return false;

			RectTransform popupRect = popup.GetComponent<RectTransform>();
			RectTransform frontRect = GUIManager.CustomGUIFront.transform as RectTransform;
			if ((Object)(object)popupRect == (Object)null || (Object)(object)frontRect == (Object)null)
				return false;

			Vector3[] corners = new Vector3[4];
			popupRect.GetWorldCorners(corners);
			Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, corners[1]);
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(frontRect, screenPoint, null, out Vector2 localPoint))
				return false;

			float displayScale = Mathf.Abs(popupRect.lossyScale.x);
			popupRect.SetParent(frontRect, false);
			popupRect.anchorMin = new Vector2(0.5f, 0.5f);
			popupRect.anchorMax = new Vector2(0.5f, 0.5f);
			popupRect.pivot = new Vector2(0f, 1f);
			popupRect.anchoredPosition = localPoint;
			popupRect.localScale = new Vector3(displayScale, displayScale, displayScale);
			popup.transform.SetAsLastSibling();
			return true;
		}

		internal static bool MoveToFrontCanvas(GameObject popup, RectTransform anchor, Vector2 localOffset)
		{
			if ((Object)(object)popup == (Object)null || (Object)(object)anchor == (Object)null ||
				(Object)(object)GUIManager.CustomGUIFront == (Object)null)
				return false;

			RectTransform popupRect = popup.GetComponent<RectTransform>();
			RectTransform frontRect = GUIManager.CustomGUIFront.transform as RectTransform;
			if ((Object)(object)popupRect == (Object)null || (Object)(object)frontRect == (Object)null)
				return false;

			Vector3[] corners = new Vector3[4];
			anchor.GetWorldCorners(corners);
			Vector3 topRightWorld = corners[2];
			Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, topRightWorld);
			float displayScale = Mathf.Abs(anchor.lossyScale.x);
			screenPoint += localOffset * displayScale;
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(frontRect, screenPoint, null, out Vector2 localPoint))
				return false;

			popupRect.SetParent(frontRect, false);
			popupRect.anchorMin = new Vector2(0.5f, 0.5f);
			popupRect.anchorMax = new Vector2(0.5f, 0.5f);
			popupRect.pivot = new Vector2(0f, 1f);
			popupRect.anchoredPosition = localPoint;
			popupRect.localScale = new Vector3(displayScale, displayScale, displayScale);
			popup.transform.SetAsLastSibling();
			return true;
		}
	}
}
