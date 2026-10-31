using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class InputFieldTestPanel
	{
		private const string PanelName = "SonicChestFilters_InputFieldTest";
		private static GameObject _panel;
		private static InputField _input;

		internal static void RegisterCommand()
		{
			try
			{
				new Terminal.ConsoleCommand(
					"scf_inputtest",
					"Open a plain Jötunn input-field test panel.",
					args => Open(args.Context),
					false, false, false, false, false, false, null, false, false, false);
				SonicChestFiltersPlugin.Debug("Registered hot-reloadable console command scf_inputtest.");
			}
			catch (System.Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not register scf_inputtest: " + ex.Message);
			}
		}

		private static void Open(Terminal context)
		{
			if (GUIManager.Instance == null || (Object)(object)GUIManager.CustomGUIFront == (Object)null)
			{
				context?.AddString("Jötunn custom UI is not ready yet. Try scf_inputtest again.");
				return;
			}

			if ((Object)(object)_panel != (Object)null)
				Object.Destroy(_panel);

			_panel = GUIManager.Instance.CreateWoodpanel(
				parent: GUIManager.CustomGUIFront.transform,
				anchorMin: new Vector2(0.5f, 0.5f),
				anchorMax: new Vector2(0.5f, 0.5f),
				position: Vector2.zero,
				width: 340f,
				height: 150f,
				draggable: false);
			if ((Object)(object)_panel == (Object)null)
			{
				context?.AddString("Jötunn could not create the input test panel.");
				return;
			}

			_panel.name = PanelName;
			RectTransform panelRect = _panel.GetComponent<RectTransform>();
			GUIManager.Instance.CreateText(
				text: "Type into this standard Jötunn input field:",
				parent: panelRect,
				anchorMin: new Vector2(0.5f, 1f),
				anchorMax: new Vector2(0.5f, 1f),
				position: new Vector2(0f, -32f),
				font: GUIManager.Instance.AveriaSerifBold,
				fontSize: 16,
				color: Color.white,
				outline: false,
				outlineColor: Color.black,
				width: 300f,
				height: 24f,
				addContentSizeFitter: false);

			GameObject inputGo = GUIManager.Instance.CreateInputField(
				parent: panelRect,
				anchorMin: new Vector2(0.5f, 0.5f),
				anchorMax: new Vector2(0.5f, 0.5f),
				position: new Vector2(0f, 8f),
				contentType: InputField.ContentType.Standard,
				placeholderText: "Type here...",
				fontSize: 16,
				width: 280f,
				height: 32f);
			_input = (Object)(object)inputGo == (Object)null ? null : inputGo.GetComponent<InputField>();
			if ((Object)(object)_input == (Object)null)
			{
				context?.AddString("Jötunn created the panel, but did not provide an InputField component.");
				return;
			}

			inputGo.name = "SonicChestFilters_InputFieldTestField";
			_input.onValueChanged.AddListener(value =>
				SonicChestFiltersPlugin.Debug("Input test value changed: '" + value + "'."));

			GameObject closeGo = GUIManager.Instance.CreateButton(
				text: "Close",
				parent: panelRect,
				anchorMin: new Vector2(0.5f, 0f),
				anchorMax: new Vector2(0.5f, 0f),
				position: new Vector2(0f, 24f),
				width: 84f,
				height: 30f);
			if ((Object)(object)closeGo != (Object)null)
				closeGo.GetComponent<Button>()?.onClick.AddListener(Close);

			_panel.SetActive(true);
			_input.ActivateInputField();
			context?.AddString("Input test panel opened. Type normally; this panel does not block player input.");
		}

		private static void Close()
		{
			if ((Object)(object)_input != (Object)null)
				_input.DeactivateInputField();
			if ((Object)(object)_panel != (Object)null)
				Object.Destroy(_panel);
			_panel = null;
			_input = null;
		}

	}
}
