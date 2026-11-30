using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// window with up to 3 blessings to pick from, used after elites and in events
public class BlessingChoicePanel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _titleText;
    // one button per choice, text shows name and description of the blessing
    [SerializeField] private List<Button> _choiceButtons = new List<Button>();
    [SerializeField] private List<TextMeshProUGUI> _choiceTexts = new List<TextMeshProUGUI>();
    // shown only when the choice can be refused (bargain event)
    [SerializeField] private Button _leaveButton;

    private Action<RunBlessing> _onFinished;

    public bool IsOpen => gameObject.activeSelf;

    // onFinished gets the chosen blessing, or null if the player left
    public void Show(string title, List<RunBlessing> choices, bool canLeave, Action<RunBlessing> onFinished)
    {
        _onFinished = onFinished;
        if (_titleText != null) _titleText.text = title;

        for (int i = 0; i < _choiceButtons.Count; i++)
        {
            Button button = _choiceButtons[i];
            button.onClick.RemoveAllListeners();

            bool hasChoice = i < choices.Count;
            button.gameObject.SetActive(hasChoice);
            if (!hasChoice) continue;

            RunBlessing blessing = choices[i];
            if (i < _choiceTexts.Count) _choiceTexts[i].text = $"{blessing.BlessingName}\n{blessing.Description}";
            button.onClick.AddListener(() => Finish(blessing));
        }

        if (_leaveButton != null)
        {
            _leaveButton.onClick.RemoveAllListeners();
            _leaveButton.gameObject.SetActive(canLeave);
            _leaveButton.onClick.AddListener(() => Finish(null));
        }

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    void Finish(RunBlessing blessing)
    {
        Hide();
        _onFinished?.Invoke(blessing);
    }
}
