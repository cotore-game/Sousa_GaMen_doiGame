using System;
using System.Collections.Generic;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine.Events;
using ADV.Core;

namespace ADV.Presentation
{
    /// <summary>
    /// 選択肢表示のPresenter層
    /// View への参照のみ持ち、ゲームロジックを持たない
    /// </summary>
    public class ChoicePresenter : IDisposable
    {
        private readonly ChoiceView _view;
        private readonly TextPresenter _textPresenter;

        public ChoicePresenter(ChoiceView view, TextPresenter textPresenter)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _textPresenter = textPresenter ?? throw new ArgumentNullException(nameof(textPresenter));
            _view.SetActive(false);
        }

        /// <summary>
        /// 選択肢UIを表示し、プレイヤーの有効入力を待機して選択肢ラベルを返す。
        /// キャンセル時は null を返す。
        /// </summary>
        public async UniTask<string> ShowChoiceAsync(
            string question,
            List<string> choices,
            CancellableTask cancellable)
        {
            _view.ClearError();
            _view.SetActive(true);
            try
            {
                await _textPresenter.DisplayTextAsync("", BuildBodyText(question, choices), 50, 30, cancellable, false);
                return await WaitForValidInputAsync(choices, cancellable);
            }
            finally
            {
                if (_view != null) _view.SetActive(false);
            }
        }

        /// <summary>
        /// 表示テキストを組み立てる。
        /// </summary>
        private static string BuildBodyText(string question, List<string> choices)
        {
            var sb = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(question))
                sb.AppendLine(question);

            foreach (var choice in choices)
                sb.AppendLine($"・{choice}");

            return "<rotate=90>" + sb.ToString().TrimEnd() + "</rotate>";
        }

        /// <summary>
        /// 選択肢と完全一致する入力が来るまでループする。
        /// 不一致の場合はエラーを一定時間表示してリトライ。
        /// </summary>
        private async UniTask<string> WaitForValidInputAsync(
            List<string> choices,
            CancellableTask cancellable)
        {
            // プレイヤーが文字を打ち直した瞬間にエラーを消すようにする
            UnityAction<string> onValueChanged = _ => _view.ClearError();

            try
            {
                _view.InputField.onValueChanged.AddListener(onValueChanged);

                while (true)
                {
                    if (cancellable?.IsCancellationRequested ?? false)
                        return null;

                    string raw = await WaitForSubmitAsync(cancellable);

                    if (raw == null) return null;   // キャンセル

                    string trimmed = raw.Trim();

                    if (choices.Contains(trimmed))
                        return trimmed;

                    // 不正入力: フィードバックを出すが、待機(Delay)せずにすぐ次の待機へ戻る
                    _view.ShowError($"「{trimmed}」は選択肢にありません");
                }
            }
            finally
            {
                if (_view != null) _view.InputField.onValueChanged.RemoveListener(onValueChanged);
            }
        }

        /// <summary>
        /// プラットフォームに応じた入力欄で、1回の回答を待つ。
        /// </summary>
        private async UniTask<string> WaitForSubmitAsync(CancellableTask cancellable)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return await WebGlChoiceInput.ReadAsync(_view.InputField, _view.ClearError, cancellable);
#else
            var tcs = new UniTaskCompletionSource<string>();
            UnityAction<string> handler = text => tcs.TrySetResult(text);
            _view.InputField.onSubmit.AddListener(handler);
            using var registration = (cancellable?.Token ?? default).Register(() => tcs.TrySetResult(null));
            try
            {
                _view.ActivateInput();
                return await tcs.Task;
            }
            finally
            {
                if (_view != null) _view.InputField.onSubmit.RemoveListener(handler);
            }
#endif
        }

        public void Dispose() { }
    }
}
