Imports System.Globalization
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class ManualOrderQuantityRules
    Public Property StepSize As Decimal
    Public Property MinQuantity As Decimal
    Public Property MaxQuantity As Decimal
    Public Property MinNotional As Decimal
    Public Property MaxNotional As Decimal
    Public Property ContractMultiplier As Decimal

    Friend Shared Function FromBinanceLimit(symbolInfo As JToken) As ManualOrderQuantityRules
        If symbolInfo Is Nothing OrElse CStr(symbolInfo("status")) <> "TRADING" Then Return Nothing
        Dim orderTypes = TryCast(symbolInfo("orderTypes"), JArray)
        If orderTypes Is Nothing OrElse Not orderTypes.Any(Function(item) CStr(item) = "LIMIT") Then Return Nothing
        Dim filters = TryCast(symbolInfo("filters"), JArray)
        If filters Is Nothing Then Return Nothing
        Dim lot = filters.FirstOrDefault(Function(item) CStr(item("filterType")) = "LOT_SIZE")
        If lot Is Nothing Then Return Nothing
        Dim rules As New ManualOrderQuantityRules With {
            .StepSize = ManualOrderQuantity.ReadRule(lot, "stepSize"),
            .MinQuantity = ManualOrderQuantity.ReadRule(lot, "minQty"),
            .MaxQuantity = ManualOrderQuantity.ReadRule(lot, "maxQty")}
        For Each ruleFilter As JToken In filters
            If CStr(ruleFilter("filterType")) = "MIN_NOTIONAL" OrElse CStr(ruleFilter("filterType")) = "NOTIONAL" Then
                rules.MinNotional = Math.Max(rules.MinNotional,
                    ManualOrderQuantity.ReadRule(ruleFilter, If(ruleFilter("notional") Is Nothing, "minNotional", "notional")))
                Dim maximum = ManualOrderQuantity.ReadRule(ruleFilter, "maxNotional", optionalRule:=True)
                If maximum > 0D Then rules.MaxNotional = If(rules.MaxNotional > 0D, Math.Min(maximum, rules.MaxNotional), maximum)
            End If
        Next
        Return rules
    End Function
End Class

Friend NotInheritable Class ManualOrderQuantity
    Private Sub New()
    End Sub

    Friend Shared Function TryRead(text As String, ByRef value As Decimal) As Boolean
        value = 0D
        If String.IsNullOrWhiteSpace(text) Then Return False
        Dim normalized = text.Trim().Replace(","c, "."c)
        If Not Decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, value) Then Return False
        Dim parts = normalized.Split("."c)
        Dim integerPart = parts(0).TrimStart("0"c)
        Dim fractionalPart = If(parts.Length = 2, parts(1).TrimEnd("0"c), String.Empty)
        Dim exact = If(integerPart.Length = 0, "0", integerPart) &
                    If(fractionalPart.Length = 0, String.Empty, "." & fractionalPart)
        ' Decimal.TryParse pode arredondar entradas maiores que a precisão do tipo.
        Return String.Equals(exact, Format(value), StringComparison.Ordinal)
    End Function

    Friend Shared Function Format(value As Decimal) As String
        Return value.ToString("0.############################", CultureInfo.InvariantCulture)
    End Function

    Friend Shared Function ReadRule(data As JToken, name As String, Optional optionalRule As Boolean = False) As Decimal
        Dim token = data(name)
        If optionalRule AndAlso (token Is Nothing OrElse token.Type = JTokenType.Null) Then Return 0D
        Dim value As Decimal
        If token Is Nothing OrElse Not TryRead(token.ToString(), value) Then
            Throw New InvalidOperationException($"Regra de quantidade indisponível ou inválida ({name}).")
        End If
        Return value
    End Function

    Friend Shared Function Validate(rules As ManualOrderQuantityRules, typedQuantity As Decimal,
                                    budget As Decimal?, price As Decimal) As Decimal
        If rules Is Nothing OrElse rules.StepSize <= 0D Then
            Throw New InvalidOperationException("As regras de quantidade para este par e tipo de ordem estão indisponíveis.")
        End If
        If price <= 0D Then Throw New ArgumentException("Informe um preço limite válido.")
        Dim quantity = If(budget.HasValue, budget.GetValueOrDefault() / price, typedQuantity)
        If quantity <= 0D Then Throw New ArgumentException("Informe uma quantidade ou valor em USDT maior que zero.")
        Dim remainder = quantity Mod rules.StepSize
        If budget.HasValue Then
            quantity -= remainder
            ' A divisão Decimal pode arredondar um quociente muito próximo do passo.
            If quantity * price > budget.Value Then quantity -= rules.StepSize
        ElseIf remainder <> 0D Then
            Throw New ArgumentException($"A quantidade digitada deve ser múltipla de {Format(rules.StepSize)}. Ajuste o campo Qtd.")
        End If
        If quantity <= 0D Then
            Throw New ArgumentException($"O valor informado não cobre o passo mínimo de {Format(rules.StepSize)}.")
        End If
        If quantity < rules.MinQuantity Then
            Throw New ArgumentException($"A quantidade final {Format(quantity)} é inferior ao mínimo de {Format(rules.MinQuantity)}.")
        End If
        If rules.MaxQuantity > 0D AndAlso quantity > rules.MaxQuantity Then
            Throw New ArgumentException($"A quantidade final {Format(quantity)} excede o máximo de {Format(rules.MaxQuantity)}.")
        End If
        Dim notional = quantity * price
        If notional < rules.MinNotional Then
            Throw New ArgumentException($"O valor final {Format(notional)} USDT é inferior ao mínimo de {Format(rules.MinNotional)} USDT.")
        End If
        If rules.MaxNotional > 0D AndAlso notional > rules.MaxNotional Then
            Throw New ArgumentException($"O valor final {Format(notional)} USDT excede o máximo de {Format(rules.MaxNotional)} USDT.")
        End If
        Return quantity
    End Function
End Class
