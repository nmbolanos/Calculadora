using System.Globalization;

namespace Calculadora
{
    public partial class MainPage : ContentPage
    {
        private string _currentInput = "0";
        private decimal? _storedValue;
        private string? _pendingOperator;
        private bool _startNewEntry = true;
        private bool _hasError;
        private Button[] _calculatorButtons = [];

        public MainPage()
        {
            InitializeComponent();
            _calculatorButtons =
            [
                BackspaceButton, ClearButton, PercentButton, DivideButton,
                SevenButton, EightButton, NineButton, MultiplyButton,
                FourButton, FiveButton, SixButton, SubtractButton,
                OneButton, TwoButton, ThreeButton, AddButton,
                SignButton, ZeroButton, DecimalButton, EqualsButton
            ];
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);

            var availableWidth = width - 24 - (CalculatorGrid.ColumnSpacing * 3);
            var availableHeight = height - 24 - (CalculatorGrid.RowSpacing * 5);
            var buttonSize = Math.Max(0, Math.Min(availableWidth / 4, availableHeight / 7));

            foreach (var button in _calculatorButtons)
            {
                button.WidthRequest = buttonSize;
                button.HeightRequest = buttonSize;
                button.CornerRadius = (int)(buttonSize / 2);
                button.HorizontalOptions = LayoutOptions.Center;
                button.VerticalOptions = LayoutOptions.Center;
                button.Padding = 0;
                button.FontSize = Math.Max(18, buttonSize * 0.28);
            }
        }

        private void OnCalculatorButtonClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button)
                return;

            var value = button.Text;
            if (value.Length == 1 && value[0] is >= '0' and <= '9')
            {
                EnterDigit(value);
                return;
            }

            switch (value)
            {
                case "⌫":
                    Backspace();
                    break;
                case "AC":
                    ClearAll();
                    break;
                case "%":
                    ApplyPercent();
                    break;
                case "+/−":
                    ToggleSign();
                    break;
                case ",":
                    EnterDecimalSeparator();
                    break;
                case "+":
                case "−":
                case "×":
                case "÷":
                    SetOperator(value);
                    break;
                case "=":
                    CalculateResult();
                    break;
            }
        }

        private void EnterDigit(string digit)
        {
            if (_hasError)
                ClearAll();

            var nextInput = _startNewEntry || _currentInput == "0"
                ? digit
                : _currentInput + digit;

            if (!decimal.TryParse(nextInput, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            {
                ShowError("Número fuera de rango");
                return;
            }

            _currentInput = nextInput;
            _startNewEntry = false;
            UpdateDisplay();
        }

        private void EnterDecimalSeparator()
        {
            if (_hasError)
                ClearAll();

            if (_startNewEntry)
            {
                _currentInput = "0.";
                _startNewEntry = false;
            }
            else if (!_currentInput.Contains('.'))
            {
                _currentInput += ".";
            }

            UpdateDisplay();
        }

        private void Backspace()
        {
            if (_hasError)
            {
                ClearAll();
                return;
            }

            if (_startNewEntry)
                return;

            _currentInput = _currentInput.Length <= 1
                ? "0"
                : _currentInput[..^1];

            if (_currentInput == "-")
                _currentInput = "0";

            UpdateDisplay();
        }

        private void ClearAll()
        {
            _currentInput = "0";
            _storedValue = null;
            _pendingOperator = null;
            _startNewEntry = true;
            _hasError = false;
            OperationLabel.Text = string.Empty;
            UpdateDisplay();
        }

        private void ToggleSign()
        {
            if (_hasError)
                return;

            if (!TryGetCurrentValue(out var currentValue))
                return;

            _currentInput = FormatNumber(-currentValue);
            UpdateDisplay();
        }

        private void ApplyPercent()
        {
            if (_hasError || !TryGetCurrentValue(out var currentValue))
                return;

            _currentInput = FormatNumber(currentValue / 100m);
            _startNewEntry = true;
            UpdateDisplay();
        }

        private void SetOperator(string operation)
        {
            if (_hasError || !TryGetCurrentValue(out var currentValue))
                return;

            if (_pendingOperator is not null && !_startNewEntry)
            {
                if (!TryCalculate(_storedValue!.Value, currentValue, _pendingOperator, out currentValue))
                    return;

                _currentInput = FormatNumber(currentValue);
            }
            else
            {
                _storedValue = currentValue;
            }

            _storedValue = currentValue;
            _pendingOperator = operation;
            _startNewEntry = true;
            OperationLabel.Text = $"{FormatNumber(currentValue)} {operation}";
            UpdateDisplay();
        }

        private void CalculateResult()
        {
            if (_hasError || _pendingOperator is null || _storedValue is null || !TryGetCurrentValue(out var currentValue))
                return;

            var operationText = $"{FormatNumber(_storedValue.Value)} {_pendingOperator} {FormatNumber(currentValue)} =";
            if (!TryCalculate(_storedValue.Value, currentValue, _pendingOperator, out var result))
                return;

            _currentInput = FormatNumber(result);
            _storedValue = null;
            _pendingOperator = null;
            _startNewEntry = true;
            OperationLabel.Text = operationText;
            UpdateDisplay();
        }

        private bool TryCalculate(decimal left, decimal right, string operation, out decimal result)
        {
            result = 0;
            if (operation == "÷" && right == 0)
            {
                ShowError("No se puede dividir entre cero");
                return false;
            }

            try
            {
                result = operation switch
                {
                    "+" => left + right,
                    "−" => left - right,
                    "×" => left * right,
                    "÷" => left / right,
                    _ => throw new InvalidOperationException($"Operador no compatible: {operation}")
                };
                return true;
            }
            catch (OverflowException)
            {
                ShowError("Resultado fuera de rango");
                return false;
            }
        }

        private bool TryGetCurrentValue(out decimal value)
        {
            return decimal.TryParse(_currentInput, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private void ShowError(string message)
        {
            _currentInput = "0";
            _storedValue = null;
            _pendingOperator = null;
            _startNewEntry = true;
            _hasError = true;
            OperationLabel.Text = message;
            ResultLabel.Text = "Error";
        }

        private void UpdateDisplay()
        {
            ResultLabel.Text = _currentInput.Replace('.', ',');
        }

        private static string FormatNumber(decimal value)
        {
            return value.ToString("G", CultureInfo.InvariantCulture);
        }
    }
}
