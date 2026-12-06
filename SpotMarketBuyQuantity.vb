Imports Newtonsoft.Json.Linq

Friend NotInheritable Class SpotMarketBuyQuantity
    Private Sub New()
    End Sub

    Friend Shared Function BinanceParameters(symbol As String, info As JToken, quoteAmount As Decimal) As String
        Dim types = TryCast(info?("orderTypes"), JArray)
        Dim filters = TryCast(info?("filters"), JArray)
        If info Is Nothing OrElse CStr(info("status")) <> "TRADING" OrElse
           Not GetFlag(info, "quoteOrderQtyMarketAllowed") OrElse
           types Is Nothing OrElse Not types.Any(Function(item) CStr(item) = "MARKET") OrElse filters Is Nothing OrElse filters.Count = 0 Then
            Throw New InvalidOperationException($"Regras de compra MARKET em USDT indisponíveis para {symbol} na Binance.")
        End If

        Dim precision = ManualOrderQuantity.ReadRule(info, "quoteAssetPrecision")
        If precision < 0D OrElse precision > 28D OrElse Decimal.Truncate(precision) <> precision Then
            Throw New InvalidOperationException("Precisão da moeda de cotação indisponível na Binance.")
        End If
        If Decimal.Round(quoteAmount, CInt(precision), MidpointRounding.ToZero) <> quoteAmount Then
            Throw New ArgumentException($"O valor em USDT excede as {precision} casas decimais aceitas pela Binance.")
        End If

        For Each item As JToken In filters
            Select Case CStr(item("filterType"))
                Case "MIN_NOTIONAL"
                    If GetFlag(item, "applyToMarket") Then
                        CheckQuoteAmount(quoteAmount, ManualOrderQuantity.ReadRule(item, "minNotional"), 0D)
                    End If
                Case "NOTIONAL"
                    Dim minimum = If(GetFlag(item, "applyMinToMarket"), ManualOrderQuantity.ReadRule(item, "minNotional"), 0D)
                    Dim maximum = If(GetFlag(item, "applyMaxToMarket"), ManualOrderQuantity.ReadRule(item, "maxNotional"), 0D)
                    CheckQuoteAmount(quoteAmount, minimum, maximum)
            End Select
        Next
        CheckQuoteAmount(quoteAmount, 0D, 0D)
        Return $"symbol={Uri.EscapeDataString(symbol)}&side=BUY&type=MARKET&quoteOrderQty={ManualOrderQuantity.Format(quoteAmount)}&recvWindow=60000"
    End Function

    Friend Shared Function GatePayload(pair As String, info As JObject, quoteAmount As Decimal) As JObject
        Dim status = CStr(info?("trade_status"))
        If (status <> "tradable" AndAlso status <> "buyable") OrElse info("min_quote_amount") Is Nothing Then
            Throw New InvalidOperationException($"Regras de compra MARKET em USDT indisponíveis para {pair} na Gate.")
        End If
        CheckQuoteAmount(quoteAmount,
                         ManualOrderQuantity.ReadRule(info, "min_quote_amount", optionalRule:=True),
                         ManualOrderQuantity.ReadRule(info, "market_order_max_money", optionalRule:=True))
        CheckQuoteAmount(quoteAmount, 0D, ManualOrderQuantity.ReadRule(info, "max_quote_amount", optionalRule:=True))
        Return New JObject From {
            {"currency_pair", pair},
            {"type", "market"},
            {"account", "spot"},
            {"side", "buy"},
            {"amount", ManualOrderQuantity.Format(quoteAmount)},
            {"time_in_force", "ioc"}}
    End Function

    Private Shared Function GetFlag(data As JToken, name As String) As Boolean
        Dim token = data(name)
        If token Is Nothing OrElse token.Type <> JTokenType.Boolean Then
            Throw New InvalidOperationException($"Regra MARKET indisponível ({name}).")
        End If
        Return CBool(token)
    End Function

    Private Shared Sub CheckQuoteAmount(amount As Decimal, minimum As Decimal, maximum As Decimal)
        If amount <= 0D Then Throw New ArgumentException("O valor em USDT deve ser maior que zero.")
        If amount < minimum Then
            Throw New ArgumentException($"O valor da compra MARKET é inferior ao mínimo de {ManualOrderQuantity.Format(minimum)} USDT.")
        End If
        If maximum > 0D AndAlso amount > maximum Then
            Throw New ArgumentException($"O valor da compra MARKET excede o máximo de {ManualOrderQuantity.Format(maximum)} USDT.")
        End If
    End Sub
End Class
