Imports System
Imports System.Collections.Generic
Imports System.Linq

Public NotInheritable Class SpotTradeBotEngine
    Private _useRecordedGridStops As Boolean
    Private ReadOnly _sync As New Object()
    Private ReadOnly _strategies As New Dictionary(Of SpotBotStrategyKind, ISpotBotStrategy)()
    Private ReadOnly _priceHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _rsiCandleHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _rsiCurrentCandles As New Dictionary(Of String, RsiCandleState)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _bollingerCandleHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _bollingerCurrentCandles As New Dictionary(Of String, CandleState)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _waveCandleHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _waveCurrentCandles As New Dictionary(Of String, CandleState)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _valueZoneM2CandleHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _valueZoneM5CandleHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _valueZoneM2CurrentCandles As New Dictionary(Of String, CandleState)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _valueZoneM5CurrentCandles As New Dictionary(Of String, CandleState)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridRegimeM15CandleHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridRegimeM15CurrentCandles As New Dictionary(Of String, CandleState)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridMacroH1CandleHistory As New Dictionary(Of String, List(Of SpotBotPricePoint))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridMacroH1CurrentCandles As New Dictionary(Of String, CandleState)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _bitcoinFlushCandleHistory As New List(Of SpotBotPricePoint)()
    Private ReadOnly _bitcoinDailyCandleHistory As New List(Of SpotBotPricePoint)()
    Private ReadOnly _lastSignals As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _lastExits As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridEntryDiagnostics As New Dictionary(Of String, Long)(StringComparer.Ordinal)
    Private ReadOnly _gridDiagnosticMinute As New Dictionary(Of (String, String), Long)()
    Private ReadOnly _gridEmergencyExits As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridRecoveryEntryPrices As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridConsecutiveStops As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _gridBlockedUntilUtc As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _riskBrakeBlockedCandidates As New Dictionary(Of String, RiskBrakeBlockedEntryObservation)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _simulationPositions As New Dictionary(Of String, SimulationPosition)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _backtestPendingEntries As New Dictionary(Of String, PendingBacktestEntry)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _backtestPendingExits As New Dictionary(Of String, PendingBacktestExit)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _lastCompletedTrades As New List(Of SpotBotSimulationTrade)()
    Private ReadOnly _configuration As New SpotBotConfiguration()
    Private _simulationQuoteBalance As Decimal
    Private _simulationRealizedPnl As Decimal
    Private _simulationCompletedTrades As Integer
    Private _simulationWinningTrades As Integer
    Private _simulationLosingTrades As Integer
    Private _simulationRequestedOrders As Integer
    Private _simulationFilledOrders As Integer
    Private _simulationRejectedOrders As Integer
    Private _simulationPartialFills As Integer
    Private _simulationLastAction As String = String.Empty
    Private _marketDataAvailable As Boolean = True
    Private _activeExecutionSnapshot As SpotBotExecutionSnapshot
    Private _activeCandleVolume As Decimal
    Private _running As Boolean
    Private _activeRunId As Long
    Private ReadOnly _persistRuns As Boolean
    Private ReadOnly _isBacktest As Boolean
    Private _restoredStatePending As Boolean
    Private _restoredConfigurationLoaded As Boolean
    Private _bitcoinFlushPausedUntilUtc As DateTime
    Private _bitcoinDailyLastPauseUtc As DateTime
    Private _bitcoinCrisisActive As Boolean
    Private _bitcoinCrisisLowestPrice As Decimal
    Private _bitcoinCrisisRecoveryCount As Integer
    Private _bitcoinCrisisDayUtc As DateTime
    Private _bitcoinReversalConfirmed As Boolean = True
    Private _bitcoinReversalLowestPrice As Decimal
    Private _bitcoinReversalRecoveryCount As Integer
    Private _bitcoinReversalLastCandleUtc As DateTime
    Private _riskBrakeState As SpotBotRiskBrakeState = SpotBotRiskBrakeState.Normal
    Private _riskBrakeSessionStartEquity As Decimal
    Private _riskBrakeManualRealizedPnl As Decimal
    Private _riskBrakePeakEquity As Decimal
    Private _riskBrakeConsecutiveLosses As Integer
    Private _riskBrakePauseUntilUtc As DateTime
    Private _riskBrakeReason As String = String.Empty
    Private _riskBrakeBlockedEntries As Integer
    Private _riskBrakeEstimatedAvoidedPnl As Decimal
    Private _riskBrakePauseCount As Integer
    Private _riskBrakeLastPauseStartedUtc As DateTime
    Private _riskBrakeLastPauseEndedUtc As DateTime

    Private NotInheritable Class RiskBrakeBlockedEntryObservation
        Public Property Symbol As String = String.Empty
        Public Property EntryPrice As Decimal
        Public Property Quantity As Decimal
        Public Property LowestObservedPrice As Decimal
        Public Property FirstObservedAtUtc As DateTime
    End Class

    Public Event SignalGenerated As EventHandler(Of SpotBotSignalEventArgs)
    Public Event SimulationUpdated As EventHandler(Of SpotBotSimulationEventArgs)

    Public Sub New()
        Me.New(True)
    End Sub

    Friend Sub New(persistRuns As Boolean)
        Me.New(persistRuns, False, Nothing)
    End Sub

    Private Sub New(persistRuns As Boolean, isBacktest As Boolean, configuration As SpotBotConfiguration)
        _persistRuns = persistRuns
        _isBacktest = isBacktest
        If configuration IsNot Nothing Then _configuration = CopyConfiguration(configuration)
        Try
            If _persistRuns Then SpotTradeBotRepository.Initialize()
        Catch ex As Exception
            Debug.WriteLine("Erro inicializando persistência do Tradebot: " & ex.Message)
        End Try

        RegisterStrategy(New SpotBotEmaCrossoverStrategy())
        RegisterStrategy(New SpotBotRsiStrategy())
        RegisterStrategy(New SpotBotBreakoutStrategy())
        RegisterStrategy(New SpotBotGridStrategy())
        RegisterStrategy(New SpotBotBollingerMeanReversionStrategy())
        RegisterStrategy(New SpotBotBollingerMeanReversionStrategy(SpotBotStrategyKind.BaseOriginalProtected))
        RegisterStrategy(New SpotBotBnfContrarianStrategy())
        RegisterStrategy(New SpotBotWavePullbackStrategy())
        RegisterStrategy(New SpotBotBreakoutRetestStrategy())
        RegisterStrategy(New SpotBotMomentumVolumeStrategy())
        RegisterStrategy(New SpotBotGridRegimeStrategy())
        RegisterStrategy(New SpotBotGridAdaptiveStrategy())
        RegisterStrategy(New SpotBotValueZonePullbackStrategy())

        Dim persistedState As SpotBotPersistedSimulationState = Nothing
        Try
            If _persistRuns AndAlso Not _isBacktest Then persistedState = SpotTradeBotRepository.LoadLatestRestorableState()
        Catch ex As Exception
            Debug.WriteLine("Erro carregando a última simulação do Tradebot: " & ex.Message)
        End Try

        SyncLock _sync
            ResetSimulationLocked()
            If persistedState IsNot Nothing Then
                RestoreSimulationLocked(persistedState)
            End If
        End SyncLock
    End Sub

    Friend Function CreateBacktestEngine(persistRuns As Boolean) As SpotTradeBotEngine
        SyncLock _sync
            Return New SpotTradeBotEngine(persistRuns, True, _configuration)
        End SyncLock
    End Function

    Public ReadOnly Property Configuration As SpotBotConfiguration
        Get
            Return _configuration
        End Get
    End Property

    Public ReadOnly Property IsRunning As Boolean
        Get
            SyncLock _sync
                Return _running
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' Trava central de mercado. Quando falso, o motor não aceita nem
    ''' processa novas cotações; isso evita que uma fonte atrasada reabra
    ''' entradas enquanto o WebSocket está offline.
    ''' </summary>
    Public ReadOnly Property MarketDataAvailable As Boolean
        Get
            SyncLock _sync
                Return _marketDataAvailable
            End SyncLock
        End Get
    End Property

    Public Sub SetMarketDataAvailability(available As Boolean)
        SyncLock _sync
            _marketDataAvailable = available
            If Not available Then
                ' Uma entrada que estava aguardando latência não pode ser
                ' executada com uma cotação velha depois da reconexão.
                _backtestPendingEntries.Clear()
                _backtestPendingExits.Clear()
                _simulationLastAction = "MERCADO offline: novas entradas suspensas"
            ElseIf _running Then
                _simulationLastAction = "MERCADO online: processamento liberado"
            End If
        End SyncLock
    End Sub

    Public ReadOnly Property IsHandbrakeAwaitingRecovery As Boolean
        Get
            SyncLock _sync
                Return _riskBrakeState = SpotBotRiskBrakeState.HardStop AndAlso Not _running
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' Indica se o coordenador de proteção do BTC está impedindo novas entradas.
    ''' A tela usa o mesmo estado para adiar atualizações automáticas do universo.
    ''' </summary>
    Public ReadOnly Property IsBitcoinProtectionBlockingEntries As Boolean
        Get
            SyncLock _sync
                Return IsBitcoinProtectionBlockingEntriesLocked(DateTime.UtcNow)
            End SyncLock
        End Get
    End Property

    Public ReadOnly Property ActiveRunId As Long
        Get
            SyncLock _sync
                Return _activeRunId
            End SyncLock
        End Get
    End Property

    Public ReadOnly Property HasRestoredState As Boolean
        Get
            SyncLock _sync
                Return _restoredStatePending AndAlso
                       (_simulationPositions.Count > 0 OrElse
                        (_riskBrakeState = SpotBotRiskBrakeState.HardStop AndAlso _activeRunId > 0))
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' Libera manualmente o Handbrake mantendo a carteira, o histórico e a run
    ''' atuais. O patrimônio atual passa a ser a nova referência de proteção para
    ''' evitar que a execução seja travada novamente no primeiro tick.
    ''' </summary>
    Public Sub ContinueAfterHandbrake()
        SyncLock _sync
            If _riskBrakeState <> SpotBotRiskBrakeState.HardStop Then Return

            ResumeAfterHandbrakeLocked("manualmente", resetBitcoinReversal:=False)
        End SyncLock
    End Sub

    Private Sub ResumeAfterHandbrakeLocked(
        origin As String,
        Optional activateNow As Boolean = False,
        Optional resetBitcoinReversal As Boolean = True)
        Dim equity = CurrentRiskBrakeEquityLocked(_configuration)
        _riskBrakeState = SpotBotRiskBrakeState.Normal
        _riskBrakeSessionStartEquity = Math.Max(0D, equity)
        _riskBrakePeakEquity = _riskBrakeSessionStartEquity
        _riskBrakeConsecutiveLosses = 0
        _riskBrakePauseUntilUtc = DateTime.MinValue
        _riskBrakeReason = $"Handbrake liberado {origin}; proteção rearmada a partir do patrimônio atual."
        _simulationLastAction = If(
            resetBitcoinReversal,
            "HANDBRAKE: execução retomada " & origin & ".",
            "HANDBRAKE: monitoramento retomado manualmente; entradas aguardam reversão confirmada do BTC.")
        _restoredStatePending = Not activateNow
        If activateNow Then _running = True
        If resetBitcoinReversal Then
            _bitcoinReversalConfirmed = True
            _bitcoinReversalLowestPrice = 0D
            _bitcoinReversalRecoveryCount = 0
            _bitcoinReversalLastCandleUtc = DateTime.MinValue
        End If
    End Sub

    Public ReadOnly Property HasRestoredConfiguration As Boolean
        Get
            SyncLock _sync
                Return _restoredConfigurationLoaded
            End SyncLock
        End Get
    End Property

    Public Sub RegisterStrategy(strategy As ISpotBotStrategy)
        If strategy Is Nothing Then Throw New ArgumentNullException(NameOf(strategy))

        SyncLock _sync
            _strategies(strategy.Kind) = strategy
        End SyncLock
    End Sub

    Public Sub SetStrategyEnabled(kind As SpotBotStrategyKind, enabled As Boolean)
        SyncLock _sync
            If kind = SpotBotStrategyKind.BtcMildDeclinePullback Then
                ' Compatibilidade com chamadas de versões anteriores: o regime
                ' agora é uma opção interna do Grid V2, não um sinal separado.
                _configuration.EnabledStrategies.Remove(kind)
                If enabled Then
                    _configuration.EnabledStrategies.Add(SpotBotStrategyKind.GridAdaptive)
                End If
                _configuration.GridV2BtcMildDeclineEnabled = enabled
                Return
            End If

            If enabled Then
                _configuration.EnabledStrategies.Add(kind)
            Else
                _configuration.EnabledStrategies.Remove(kind)
            End If

            If kind = SpotBotStrategyKind.GridAdaptive OrElse kind = SpotBotStrategyKind.GridRegime Then
                ' O regime BTC Leve Queda é uma camada automática do Grid V2.
                _configuration.GridV2BtcMildDeclineEnabled =
                    _configuration.EnabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
                    _configuration.EnabledStrategies.Contains(SpotBotStrategyKind.GridRegime)
            End If
        End SyncLock
    End Sub

    Public Sub EnableAllStrategies()
        SyncLock _sync
            For Each kind In _strategies.Keys
                _configuration.EnabledStrategies.Add(kind)
            Next
            _configuration.GridV2BtcMildDeclineEnabled =
                _configuration.EnabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
                _configuration.EnabledStrategies.Contains(SpotBotStrategyKind.GridRegime)
        End SyncLock
    End Sub

    Public Sub DisableAllStrategies()
        SyncLock _sync
            _configuration.EnabledStrategies.Clear()
            _configuration.GridV2BtcMildDeclineEnabled = False
        End SyncLock
    End Sub

    Public Sub Start()
        Dim configurationSnapshot As SpotBotConfiguration
        Dim runId As Long
        Dim resumeExisting As Boolean

        SyncLock _sync
            If _running Then Return
            _running = True
            configurationSnapshot = CopyConfiguration(_configuration)
            resumeExisting = _restoredStatePending AndAlso _activeRunId > 0
            runId = _activeRunId
        End SyncLock

        If Not _persistRuns Then Return
        Try
            If Not resumeExisting Then
                runId = SpotTradeBotRepository.StartRun(configurationSnapshot, _isBacktest)
            End If

            SyncLock _sync
                _activeRunId = runId
                _restoredStatePending = False
            End SyncLock

            If resumeExisting Then
                SpotTradeBotRepository.UpdateRun(
                    runId,
                    GetSimulationSnapshot(),
                    "RUNNING")
                SpotTradeBotRepository.UpdateGridConfiguration(runId, configurationSnapshot)
                SpotTradeBotRepository.SaveOpenPositions(runId, GetOpenPositions())
                SpotTradeBotRepository.SaveGridGuards(runId, GetGridGuardStates())
            End If
            SpotTradeBotRepository.SaveEquitySnapshot(runId, GetSimulationSnapshot())
        Catch ex As Exception
            Debug.WriteLine("Erro iniciando persistência da simulação: " & ex.Message)
        End Try
    End Sub

    Public Sub [Stop]()
        Dim runId As Long
        Dim snapshot As SpotBotSimulationSnapshot

        SyncLock _sync
            _running = False
            runId = _activeRunId
            FinalizeRiskBrakeBlockedEntriesLocked(DateTime.UtcNow, _configuration)
            snapshot = BuildSimulationSnapshotLocked(_configuration)
            _activeRunId = 0
            _restoredStatePending = False
        End SyncLock

        If runId <= 0 Then Return

        Try
            SpotTradeBotRepository.SaveOpenPositions(runId, GetOpenPositions())
            SpotTradeBotRepository.SaveGridGuards(runId, GetGridGuardStates())
            SpotTradeBotRepository.UpdateRun(runId, snapshot, "STOPPED", DateTime.UtcNow)
            SpotTradeBotRepository.SaveEquitySnapshot(runId, snapshot)
        Catch ex As Exception
            Debug.WriteLine("Erro salvando resultado da simulação: " & ex.Message)
        End Try
    End Sub

    ''' <summary>
    ''' Persiste um ponto de recuperação sem interromper o paper trading.
    ''' É usado antes de uma perda de conectividade e também pode ser chamado
    ''' por uma rotina de manutenção sem fechar a run.
    ''' </summary>
    Public Sub Checkpoint()
        Dim runId As Long
        Dim snapshot As SpotBotSimulationSnapshot
        Dim running As Boolean

        SyncLock _sync
            runId = _activeRunId
            running = _running
            snapshot = BuildSimulationSnapshotLocked(_configuration)
        End SyncLock

        If runId <= 0 Then Return

        Try
            SpotTradeBotRepository.SaveOpenPositions(runId, GetOpenPositions())
            SpotTradeBotRepository.SaveGridGuards(runId, GetGridGuardStates())
            SpotTradeBotRepository.UpdateRun(
                runId,
                snapshot,
                If(running, "RUNNING", "STOPPED"))
            SpotTradeBotRepository.SaveEquitySnapshot(runId, snapshot)
        Catch ex As Exception
            Debug.WriteLine("Erro salvando checkpoint da simulação: " & ex.Message)
        End Try
    End Sub

    Public Sub ResetHistory(Optional symbol As String = Nothing)
        SyncLock _sync
            If String.IsNullOrWhiteSpace(symbol) Then
                _priceHistory.Clear()
                _rsiCandleHistory.Clear()
                _rsiCurrentCandles.Clear()
                _bollingerCandleHistory.Clear()
                _bollingerCurrentCandles.Clear()
                _waveCandleHistory.Clear()
                _waveCurrentCandles.Clear()
                _valueZoneM2CandleHistory.Clear()
                _valueZoneM5CandleHistory.Clear()
                _valueZoneM2CurrentCandles.Clear()
                _valueZoneM5CurrentCandles.Clear()
                _gridRegimeM15CandleHistory.Clear()
                _gridRegimeM15CurrentCandles.Clear()
                _gridMacroH1CandleHistory.Clear()
                _gridMacroH1CurrentCandles.Clear()
                _bitcoinFlushCandleHistory.Clear()
                _bitcoinDailyCandleHistory.Clear()
                _lastSignals.Clear()
                _lastExits.Clear()
                _gridEmergencyExits.Clear()
                _gridRecoveryEntryPrices.Clear()
                _gridConsecutiveStops.Clear()
                _gridBlockedUntilUtc.Clear()
                _backtestPendingEntries.Clear()
                _backtestPendingExits.Clear()
                _bitcoinFlushPausedUntilUtc = DateTime.MinValue
                _bitcoinDailyLastPauseUtc = DateTime.MinValue
                _bitcoinCrisisActive = False
                _bitcoinCrisisLowestPrice = 0D
                _bitcoinCrisisRecoveryCount = 0
                _bitcoinCrisisDayUtc = DateTime.MinValue
                _bitcoinReversalConfirmed = True
                _bitcoinReversalLowestPrice = 0D
                _bitcoinReversalRecoveryCount = 0
                _bitcoinReversalLastCandleUtc = DateTime.MinValue
                ResetSimulationLocked()
                If Not _running Then
                    _activeRunId = 0
                    _restoredStatePending = False
                End If
            Else
                Dim normalized = NormalizeSymbol(symbol)
                _priceHistory.Remove(normalized)
                _rsiCandleHistory.Remove(normalized)
                _rsiCurrentCandles.Remove(normalized)
                _bollingerCandleHistory.Remove(normalized)
                _bollingerCurrentCandles.Remove(normalized)
                _waveCandleHistory.Remove(normalized)
                _waveCurrentCandles.Remove(normalized)
                _valueZoneM2CandleHistory.Remove(normalized)
                _valueZoneM5CandleHistory.Remove(normalized)
                _valueZoneM2CurrentCandles.Remove(normalized)
                _valueZoneM5CurrentCandles.Remove(normalized)
                _gridRegimeM15CandleHistory.Remove(normalized)
                _gridRegimeM15CurrentCandles.Remove(normalized)
                _gridMacroH1CandleHistory.Remove(normalized)
                _gridMacroH1CurrentCandles.Remove(normalized)
                If String.Equals(normalized, "BTC", StringComparison.OrdinalIgnoreCase) Then
                    _bitcoinFlushCandleHistory.Clear()
                    _bitcoinDailyCandleHistory.Clear()
                    _bitcoinFlushPausedUntilUtc = DateTime.MinValue
                    _bitcoinDailyLastPauseUtc = DateTime.MinValue
                    _bitcoinCrisisActive = False
                    _bitcoinCrisisLowestPrice = 0D
                    _bitcoinCrisisRecoveryCount = 0
                    _bitcoinCrisisDayUtc = DateTime.MinValue
                    _bitcoinReversalConfirmed = True
                    _bitcoinReversalLowestPrice = 0D
                    _bitcoinReversalRecoveryCount = 0
                    _bitcoinReversalLastCandleUtc = DateTime.MinValue
                End If
                For Each key In _lastSignals.Keys.
                    Where(Function(item) item.StartsWith(normalized & "|", StringComparison.OrdinalIgnoreCase)).
                    ToList()
                    _lastSignals.Remove(key)
                Next
                _lastExits.Remove(normalized)
                _gridEmergencyExits.Remove(normalized)
                _gridRecoveryEntryPrices.Remove(normalized)
                _gridConsecutiveStops.Remove(normalized)
                _gridBlockedUntilUtc.Remove(normalized)

                If Not _running Then
                    _activeRunId = 0
                    _restoredStatePending = False
                End If
            End If
        End SyncLock
    End Sub

    Public Async Function WarmupHistoricalDataAsync(
        symbols As IEnumerable(Of String),
        loader As Func(Of String, String, Integer, Task(Of List(Of DcaCandle))),
        Optional allowRunning As Boolean = False) As Task(Of SpotBotWarmupSummary)

        If loader Is Nothing Then Throw New ArgumentNullException(NameOf(loader))

        Dim requestedSymbols = If(symbols, Enumerable.Empty(Of String)()).
            Where(Function(item) Not String.IsNullOrWhiteSpace(item)).
            Select(Function(item) NormalizeSymbol(item)).
            Where(Function(item) Not String.IsNullOrWhiteSpace(item)).
            Distinct(StringComparer.OrdinalIgnoreCase).
            ToList()

        Dim summary As New SpotBotWarmupSummary With {
            .RequestedSymbols = requestedSymbols.Count
        }

        Dim configurationSnapshot As SpotBotConfiguration
        SyncLock _sync
            If _running AndAlso Not allowRunning Then
                Throw New InvalidOperationException("O histórico do TradeBot só pode ser aquecido antes de iniciar a simulação.")
            End If

            configurationSnapshot = CopyConfiguration(_configuration)
        End SyncLock

        If (configurationSnapshot.BitcoinFlushProtectionEnabled OrElse
            configurationSnapshot.BitcoinDailyProtectionEnabled OrElse
            configurationSnapshot.BitcoinCrisisProtectionEnabled OrElse
            configurationSnapshot.GridV2BtcMildDeclineEnabled) AndAlso
           Not requestedSymbols.Contains("BTC", StringComparer.OrdinalIgnoreCase) Then
            requestedSymbols.Add("BTC")
        End If
        summary.RequestedSymbols = requestedSymbols.Count

        Dim requirements = BuildWarmupRequirements(configurationSnapshot)
        summary.Intervals.AddRange(requirements.Select(Function(item) item.Interval))

        If requirements.Count = 0 OrElse requestedSymbols.Count = 0 Then
            Return summary
        End If

        For Each symbol In requestedSymbols
            Dim symbolLoaded = False

            For Each requirement In requirements
                Dim loaded As List(Of DcaCandle) = Nothing
                Try
                    loaded = Await loader(symbol, requirement.Interval, requirement.Limit)
                Catch ex As Exception
                    Debug.WriteLine(
                        $"[TRADEBOT WARMUP] Erro carregando {symbol} {requirement.Interval}: {ex.Message}")
                End Try

                Dim closed = If(loaded, New List(Of DcaCandle)()).
                    Where(Function(item) item IsNot Nothing AndAlso
                                      item.IsClosed AndAlso
                                      item.Low > 0D AndAlso
                                      item.Close > 0D).
                    OrderBy(Function(item) item.StartUtc).
                    ToList()

                If closed.Count = 0 Then Continue For

                SyncLock _sync
                    SeedHistoricalCandlesLocked(symbol, requirement.Interval, closed, configurationSnapshot)
                End SyncLock

                symbolLoaded = True
                summary.TotalCandles += closed.Count
            Next

            If symbolLoaded Then
                summary.LoadedSymbols += 1
            Else
                summary.FailedSymbols.Add(symbol)
            End If
        Next

        If summary.LoadedSymbols = 0 Then
            Throw New InvalidOperationException(
                "Não foi possível carregar candles históricos para nenhum ativo do universo do TradeBot.")
        End If

        Return summary
    End Function

    Private Shared Function BuildWarmupRequirements(
        configuration As SpotBotConfiguration) As List(Of WarmupRequirement)

        Dim result As New List(Of WarmupRequirement)()
        Dim enabled = configuration.EnabledStrategies

        Dim needsOneMinute = configuration.BitcoinFlushProtectionEnabled OrElse
                             configuration.BitcoinDailyProtectionEnabled OrElse
                             configuration.BitcoinCrisisProtectionEnabled OrElse
                             enabled.Contains(SpotBotStrategyKind.EmaCrossover) OrElse
                             enabled.Contains(SpotBotStrategyKind.Rsi) OrElse
                             enabled.Contains(SpotBotStrategyKind.Breakout) OrElse
                             enabled.Contains(SpotBotStrategyKind.MomentumVolume) OrElse
                             enabled.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
                             enabled.Contains(SpotBotStrategyKind.ValueZonePullback)

        If needsOneMinute Then
            Dim oneMinuteLimit = Math.Max(
                60,
                Math.Max(
                    configuration.MaximumPriceHistory,
                    Math.Max(configuration.RsiPeriod + 20, configuration.GridV2Lookback + 10)))
            AddWarmupRequirement(result, "1m", oneMinuteLimit)
        End If

        If configuration.BitcoinFlushProtectionEnabled OrElse
           configuration.BitcoinDailyProtectionEnabled OrElse
           configuration.BitcoinCrisisProtectionEnabled OrElse
           configuration.GridV2BtcMildDeclineEnabled Then
            AddWarmupRequirement(result, "1d", 30)
        End If

        If enabled.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
           enabled.Contains(SpotBotStrategyKind.ValueZonePullback) Then
            Dim fiveMinuteLimit = Math.Max(
                60,
                Math.Max(
                    configuration.ValueZoneSlowEmaPeriod + configuration.ValueZoneStructureLookback + 10,
                    configuration.GridV2SlowEmaPeriod + 10))
            AddWarmupRequirement(result, "5m", fiveMinuteLimit)
        End If

        If enabled.Contains(SpotBotStrategyKind.GridAdaptive) Then
            ' O Grid usa o 1m apenas para o toque/execução, confirma a rejeição
            ' no 5m e lê o regime estrutural no 15m.
            Dim regimeLimit = Math.Max(
                60,
                Math.Max(configuration.GridV2SlowEmaPeriod + 10,
                         configuration.GridV2VolatilityPeriod + 10))
            AddWarmupRequirement(result, "15m", regimeLimit)
            If configuration.GridV2MacroFilterEnabled Then
                AddWarmupRequirement(result, "1h", Math.Max(60, configuration.GridV2SlowEmaPeriod + 10))
            End If
        End If

        Dim needsBollingerCandles = enabled.Contains(SpotBotStrategyKind.BollingerMeanReversion) OrElse
                                    enabled.Contains(SpotBotStrategyKind.BaseOriginalProtected) OrElse
                                    enabled.Contains(SpotBotStrategyKind.BnfContrarian)
        Dim needsWaveCandles = enabled.Contains(SpotBotStrategyKind.WavePullback) OrElse
                               enabled.Contains(SpotBotStrategyKind.BreakoutRetest)

        If needsBollingerCandles OrElse needsWaveCandles Then
            Dim slowLimit = Math.Max(
                30,
                Math.Max(
                    configuration.BollingerPeriod + 5,
                    Math.Max(
                        configuration.WaveEmaPeriod + configuration.WaveSlopeLookback + 5,
                        configuration.BreakoutPeriod + 5)))
            Dim interval = If(configuration.BollingerCandleMinutes = 240, "4h", "1d")
            AddWarmupRequirement(result, interval, slowLimit)
        End If

        Return result
    End Function

    Private Shared Sub AddWarmupRequirement(
        requirements As List(Of WarmupRequirement),
        interval As String,
        limit As Integer)

        If requirements.Any(Function(item) String.Equals(item.Interval, interval, StringComparison.OrdinalIgnoreCase)) Then
            Return
        End If

        requirements.Add(New WarmupRequirement With {
            .Interval = interval,
            .Limit = Math.Max(30, Math.Min(1000, limit))})
    End Sub

    Private Sub SeedHistoricalCandlesLocked(
        symbol As String,
        interval As String,
        candles As IReadOnlyList(Of DcaCandle),
        configuration As SpotBotConfiguration)

        Dim points = candles.
            Where(Function(item) item IsNot Nothing AndAlso item.Close > 0D).
            Select(Function(item) New SpotBotPricePoint(
                DateTime.SpecifyKind(item.StartUtc, DateTimeKind.Utc),
                item.Close,
                item.Open,
                item.High,
                item.Low,
                item.Volume)).
            OrderBy(Function(item) item.TimestampUtc).
            ToList()

        If points.Count = 0 Then Return

        Select Case interval.ToLowerInvariant()
            Case "1m"
                If String.Equals(symbol, "BTC", StringComparison.OrdinalIgnoreCase) AndAlso
                   configuration.BitcoinFlushProtectionEnabled Then
                    _bitcoinFlushCandleHistory.Clear()
                    Dim protectionHistoryLimit = Math.Max(
                        60,
                        Math.Max(
                            configuration.BitcoinFlushLookbackMinutes + configuration.BitcoinFlushVolumeLookback + 5,
                            configuration.MaximumPriceHistory))
                    _bitcoinFlushCandleHistory.AddRange(
                        points.Skip(Math.Max(0, points.Count - protectionHistoryLimit)))
                End If

                ReplaceHistoryLocked(_priceHistory, symbol, points, configuration.MaximumPriceHistory)
                ReplaceHistoryLocked(_rsiCandleHistory, symbol, points, configuration.MaximumPriceHistory)
                _rsiCurrentCandles(symbol) = New RsiCandleState With {
                    .StartUtc = TruncateToMinute(DateTime.UtcNow),
                    .Open = points.Last().Close,
                    .High = points.Last().Close,
                    .Low = points.Last().Close,
                    .Close = points.Last().Close}

                If configuration.EnabledStrategies.Contains(SpotBotStrategyKind.ValueZonePullback) OrElse
                   (configuration.EnabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) AndAlso
                    configuration.GridV2BtcMildDeclineEnabled) Then
                    Dim twoMinutePoints = AggregateCandlePoints(points, 2)
                    ReplaceHistoryLocked(_valueZoneM2CandleHistory, symbol, twoMinutePoints, configuration.MaximumPriceHistory)
                    _valueZoneM2CurrentCandles(symbol) = CreateCandleState(
                        TruncateToFixedInterval(points.Last().TimestampUtc, 2).AddMinutes(2),
                        points.Last().Close)
                End If

            Case "1d"
                If String.Equals(symbol, "BTC", StringComparison.OrdinalIgnoreCase) AndAlso
                    (configuration.BitcoinFlushProtectionEnabled OrElse
                     configuration.BitcoinDailyProtectionEnabled OrElse
                     configuration.BitcoinCrisisProtectionEnabled OrElse
                     configuration.GridV2BtcMildDeclineEnabled) Then
                    _bitcoinDailyCandleHistory.Clear()
                    Dim dailyHistoryLimit = Math.Max(30, Math.Min(365, configuration.MaximumPriceHistory))
                    _bitcoinDailyCandleHistory.AddRange(
                        points.Skip(Math.Max(0, points.Count - dailyHistoryLimit)))
                    EvaluateBitcoinCrisisFromHistoryLocked(configuration)
                End If

                If configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BollingerMeanReversion) OrElse
                   configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BaseOriginalProtected) OrElse
                   configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BnfContrarian) Then
                    ReplaceHistoryLocked(_bollingerCandleHistory, symbol, points, configuration.MaximumPriceHistory)
                    _bollingerCurrentCandles(symbol) = CreateCandleState(
                        TruncateToBollingerInterval(DateTime.UtcNow, 1440),
                        points.Last().Close)
                End If

                If configuration.EnabledStrategies.Contains(SpotBotStrategyKind.WavePullback) OrElse
                   configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BreakoutRetest) Then
                    ReplaceHistoryLocked(_waveCandleHistory, symbol, points, configuration.MaximumPriceHistory)
                    _waveCurrentCandles(symbol) = CreateCandleState(
                        TruncateToBollingerInterval(DateTime.UtcNow, 1440),
                        points.Last().Close)
                End If

            Case "5m"
                ReplaceHistoryLocked(_valueZoneM5CandleHistory, symbol, points, configuration.MaximumPriceHistory)
                _valueZoneM5CurrentCandles(symbol) = CreateCandleState(
                    TruncateToFixedInterval(points.Last().TimestampUtc, 5).AddMinutes(5),
                    points.Last().Close)

            Case "15m"
                ReplaceHistoryLocked(_gridRegimeM15CandleHistory, symbol, points, configuration.MaximumPriceHistory)
                _gridRegimeM15CurrentCandles(symbol) = CreateCandleState(
                    TruncateToFixedInterval(points.Last().TimestampUtc, 15).AddMinutes(15),
                    points.Last().Close)

            Case "1h"
                ReplaceHistoryLocked(_gridMacroH1CandleHistory, symbol, points, configuration.MaximumPriceHistory)
                _gridMacroH1CurrentCandles(symbol) = CreateCandleState(
                    TruncateToFixedInterval(points.Last().TimestampUtc, 60).AddMinutes(60),
                    points.Last().Close)

            Case "4h"
                Dim slowIntervalMinutes = 240
                If configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BollingerMeanReversion) OrElse
                   configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BaseOriginalProtected) OrElse
                   configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BnfContrarian) Then
                    ReplaceHistoryLocked(_bollingerCandleHistory, symbol, points, configuration.MaximumPriceHistory)
                    _bollingerCurrentCandles(symbol) = CreateCandleState(
                        TruncateToBollingerInterval(DateTime.UtcNow, slowIntervalMinutes),
                        points.Last().Close)
                End If

                If configuration.EnabledStrategies.Contains(SpotBotStrategyKind.WavePullback) OrElse
                   configuration.EnabledStrategies.Contains(SpotBotStrategyKind.BreakoutRetest) Then
                    ReplaceHistoryLocked(_waveCandleHistory, symbol, points, configuration.MaximumPriceHistory)
                    _waveCurrentCandles(symbol) = CreateCandleState(
                        TruncateToBollingerInterval(DateTime.UtcNow, slowIntervalMinutes),
                        points.Last().Close)
                End If
        End Select
    End Sub

    Private Shared Sub ReplaceHistoryLocked(
        target As Dictionary(Of String, List(Of SpotBotPricePoint)),
        symbol As String,
        points As IEnumerable(Of SpotBotPricePoint),
        maximum As Integer)

        Dim history = points.
            Where(Function(item) item IsNot Nothing AndAlso item.Close > 0D).
            OrderBy(Function(item) item.TimestampUtc).
            ToList()
        Dim limit = Math.Max(30, maximum)
        If history.Count > limit Then
            history.RemoveRange(0, history.Count - limit)
        End If
        target(symbol) = history
    End Sub

    Private Shared Function AggregateCandlePoints(
        points As IReadOnlyList(Of SpotBotPricePoint),
        intervalMinutes As Integer) As List(Of SpotBotPricePoint)

        Dim buckets As New Dictionary(Of DateTime, CandleAggregation)()
        For Each point In points
            If point Is Nothing OrElse point.Close <= 0D Then Continue For
            Dim bucketStart = TruncateToFixedInterval(point.TimestampUtc, intervalMinutes)
            Dim bucket As CandleAggregation = Nothing
            If Not buckets.TryGetValue(bucketStart, bucket) Then
                bucket = New CandleAggregation With {
                    .StartUtc = bucketStart,
                    .Open = point.Open,
                    .High = point.High,
                    .Low = point.Low,
                    .Close = point.Close,
                    .Volume = point.Volume}
                buckets(bucketStart) = bucket
            Else
                bucket.High = Math.Max(bucket.High, point.High)
                bucket.Low = Math.Min(bucket.Low, point.Low)
                bucket.Close = point.Close
                bucket.Volume += point.Volume
            End If
        Next

        Return buckets.Values.
            OrderBy(Function(item) item.StartUtc).
            Select(Function(item) New SpotBotPricePoint(
                item.StartUtc,
                item.Close,
                item.Open,
                item.High,
                item.Low,
                item.Volume)).
            ToList()
    End Function

    Private Shared Function CreateCandleState(startUtc As DateTime, price As Decimal) As CandleState
        Return New CandleState With {
            .StartUtc = startUtc,
            .Open = price,
            .High = price,
            .Low = price,
            .Close = price}
    End Function

    Private Sub ResetBitcoinCrisisLocked()
        _bitcoinCrisisActive = False
        _bitcoinCrisisLowestPrice = 0D
        _bitcoinCrisisRecoveryCount = 0
        _bitcoinCrisisDayUtc = DateTime.MinValue
    End Sub

    Private Sub BeginBitcoinReversalTrackingLocked(candle As SpotBotPricePoint)
        _bitcoinReversalConfirmed = False
        _bitcoinReversalRecoveryCount = 0
        _bitcoinReversalLastCandleUtc = DateTime.MinValue
        If _bitcoinDailyCandleHistory.Count > 0 Then
            Dim latestDaily = _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 1)
            _bitcoinReversalLowestPrice = If(latestDaily.Low > 0D, latestDaily.Low, latestDaily.Close)
        Else
            ' Sem histórico diário, aguarda o próximo candle diário fechado.
            _bitcoinReversalLowestPrice = 0D
        End If
    End Sub

    Private Function GetBitcoinRollingLowLocked(endIndex As Integer, lookback As Integer) As Decimal
        If endIndex < 0 OrElse lookback <= 0 Then Return 0D

        Dim startIndex = Math.Max(0, endIndex - lookback + 1)
        Dim lows = _bitcoinDailyCandleHistory.
            Skip(startIndex).
            Take(endIndex - startIndex + 1).
            Where(Function(item) item IsNot Nothing AndAlso item.Low > 0D).
            Select(Function(item) item.Low).
            ToList()
        Return If(lows.Count = 0, 0D, lows.Min())
    End Function

    Private Function GetBitcoinRollingHighLocked(endIndex As Integer, lookback As Integer) As Decimal
        If endIndex < 0 OrElse lookback <= 0 Then Return 0D

        Dim startIndex = Math.Max(0, endIndex - lookback + 1)
        Dim highs = _bitcoinDailyCandleHistory.
            Skip(startIndex).
            Take(endIndex - startIndex + 1).
            Where(Function(item) item IsNot Nothing AndAlso item.High > 0D).
            Select(Function(item) item.High).
            ToList()
        Return If(highs.Count = 0, 0D, highs.Max())
    End Function

    Private Function GetBitcoinAverageVolumeLocked(endIndex As Integer, lookback As Integer) As Decimal
        If endIndex < 0 OrElse lookback <= 0 Then Return 0D

        Dim startIndex = Math.Max(0, endIndex - lookback + 1)
        Dim volumes = _bitcoinDailyCandleHistory.
            Skip(startIndex).
            Take(endIndex - startIndex + 1).
            Where(Function(item) item IsNot Nothing AndAlso item.Volume > 0D).
            Select(Function(item) item.Volume).
            ToList()
        Return If(volumes.Count = 0, 0D, volumes.Average())
    End Function

    Private Sub UpdateBitcoinReversalTrackingLocked(candle As SpotBotPricePoint)
        If _bitcoinReversalConfirmed OrElse candle Is Nothing OrElse
           candle.Close <= 0D OrElse candle.Low <= 0D OrElse
           candle.TimestampUtc = _bitcoinReversalLastCandleUtc Then
            Return
        End If

        _bitcoinReversalLastCandleUtc = candle.TimestampUtc
        If _bitcoinReversalLowestPrice <= 0D Then
            _bitcoinReversalLowestPrice = candle.Low
        ElseIf candle.Low < _bitcoinReversalLowestPrice Then
            ' A new daily low moves the candidate bottom and requires a new
            ' structural confirmation; it does not count as a confirmation by
            ' itself.
            _bitcoinReversalLowestPrice = candle.Low
        End If

        If _bitcoinDailyCandleHistory.Count < 8 Then
            _bitcoinReversalRecoveryCount = 0
            Return
        End If

        Dim previousIndex = _bitcoinDailyCandleHistory.Count - 2
        Dim previousCandle = _bitcoinDailyCandleHistory(previousIndex)
        Dim weeklyLow = GetBitcoinRollingLowLocked(previousIndex, 7)
        Dim monthlyLow = GetBitcoinRollingLowLocked(previousIndex, 30)
        Dim previousSwingHigh = GetBitcoinRollingHighLocked(previousIndex, 3)
        Dim averageVolume = GetBitcoinAverageVolumeLocked(
            previousIndex,
            Math.Max(5, _configuration.BitcoinFlushVolumeLookback))
        Dim recoveryPercent = Math.Max(0.1D, _configuration.BitcoinCrisisRecoveryPercent)
        Dim recoveryPrice = _bitcoinReversalLowestPrice * (1D + recoveryPercent / 100D)
        Dim ema9 = CalculateRecoveryEma(_bitcoinDailyCandleHistory, 9)
        Dim hasWeeklyContext = previousIndex + 1 >= 7
        Dim hasMonthlyContext = previousIndex + 1 >= 30
        Dim bottomRegion = (hasWeeklyContext AndAlso weeklyLow > 0D AndAlso candle.Low <= weeklyLow * 1.03D) OrElse
                           (hasMonthlyContext AndAlso monthlyLow > 0D AndAlso candle.Low <= monthlyLow * 1.05D)
        Dim structureBreak = previousSwingHigh > 0D AndAlso
                             candle.High > previousSwingHigh AndAlso
                             candle.Close > previousCandle.Close
        Dim buyerVolumeMultiplier = Math.Max(1.2D, _configuration.BitcoinCrisisRecoveryVolumeMultiplier)
        Dim buyerVolumeConfirmed = averageVolume > 0D AndAlso
                                   candle.Volume >= averageVolume * buyerVolumeMultiplier
        Dim recoveryConfirmed = bottomRegion AndAlso
                                candle.IsBullish AndAlso
                                structureBreak AndAlso
                                buyerVolumeConfirmed AndAlso
                                recoveryPrice > 0D AndAlso
                                candle.Close >= recoveryPrice AndAlso
                                ema9 > 0D AndAlso
                                candle.Close >= ema9

        _bitcoinReversalRecoveryCount = If(recoveryConfirmed, 1, 0)
        If recoveryConfirmed Then
            _bitcoinReversalConfirmed = True
        End If
    End Sub

    Private Function IsBitcoinProtectionBlockingEntriesLocked(timestampUtc As DateTime) As Boolean
        If _configuration.BitcoinCrisisProtectionEnabled AndAlso (_bitcoinCrisisActive OrElse Not _bitcoinReversalConfirmed) Then Return True

        Dim timedPauseActive = _bitcoinFlushPausedUntilUtc > timestampUtc AndAlso
                               (_configuration.BitcoinFlushProtectionEnabled OrElse
                                _configuration.BitcoinDailyProtectionEnabled)
        Return timedPauseActive
    End Function

    Private Function UpdateBitcoinCrisisFromDailyCandleLocked(
        currentCandle As SpotBotPricePoint,
        referenceCandle As SpotBotPricePoint,
        configuration As SpotBotConfiguration,
        nowUtc As DateTime,
        ByRef activationReason As String) As Boolean

        activationReason = String.Empty
        If configuration Is Nothing OrElse Not configuration.BitcoinCrisisProtectionEnabled OrElse
           currentCandle Is Nothing OrElse referenceCandle Is Nothing OrElse
           currentCandle.Close <= 0D OrElse referenceCandle.Close <= 0D Then
            If configuration Is Nothing OrElse Not configuration.BitcoinCrisisProtectionEnabled Then
                ResetBitcoinCrisisLocked()
            End If
            Return _bitcoinCrisisActive
        End If

        Dim currentDayUtc = currentCandle.TimestampUtc.ToUniversalTime().Date
        If _bitcoinCrisisActive AndAlso
           _bitcoinCrisisDayUtc <> DateTime.MinValue AndAlso
           currentDayUtc > _bitcoinCrisisDayUtc.Date Then
            ResetBitcoinCrisisLocked()
        End If

        Dim dailyDropPercent = Math.Max(
            0D,
            (referenceCandle.Close - currentCandle.Close) / referenceCandle.Close * 100D)
        Dim drawdownPercent = If(
            currentCandle.High <= 0D,
            0D,
            Math.Max(0D, (currentCandle.High - currentCandle.Close) / currentCandle.High * 100D))
        Dim dropThreshold = Math.Max(0.1D, configuration.BitcoinCrisisDropPercent)
        Dim drawdownThreshold = Math.Max(0.1D, configuration.BitcoinCrisisDrawdownPercent)
        Dim crisisTriggered = currentCandle.IsBearish AndAlso
                              (dailyDropPercent >= dropThreshold OrElse
                               drawdownPercent >= drawdownThreshold)

        If crisisTriggered Then
            Dim wasActive = _bitcoinCrisisActive
            _bitcoinCrisisActive = True
            _bitcoinCrisisDayUtc = currentDayUtc
            _bitcoinCrisisLowestPrice = If(
                _bitcoinCrisisLowestPrice > 0D,
                Math.Min(_bitcoinCrisisLowestPrice, currentCandle.Low),
                Math.Min(currentCandle.Low, currentCandle.Close))
            If Not wasActive Then
                _bitcoinCrisisRecoveryCount = 0
                If _bitcoinReversalConfirmed Then
                    BeginBitcoinReversalTrackingLocked(Nothing)
                End If
                activationReason =
                    $"MODO CRISE BTC: queda diária {dailyDropPercent:0.##}% ou drawdown {drawdownPercent:0.##}%; " &
                    "novas entradas bloqueadas até região de fundo e confirmação diária de reversão."
            End If
        End If

        Return _bitcoinCrisisActive
    End Function

    Private Sub EvaluateBitcoinCrisisFromHistoryLocked(configuration As SpotBotConfiguration)
        If configuration Is Nothing OrElse Not configuration.BitcoinCrisisProtectionEnabled OrElse
           _bitcoinDailyCandleHistory.Count < 2 Then
            Return
        End If

        Dim currentCandle = _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 1)
        Dim referenceCandle = _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 2)
        Dim activationReason As String = Nothing
        UpdateBitcoinCrisisFromDailyCandleLocked(
            currentCandle,
            referenceCandle,
            configuration,
            DateTime.UtcNow,
            activationReason)
    End Sub

    Private Sub UpdateBitcoinCrisisRecoveryLocked(
        currentCandle As SpotBotPricePoint,
        nowUtc As DateTime,
        configuration As SpotBotConfiguration,
        status As SpotBotBitcoinFlushStatus)

        If configuration Is Nothing OrElse Not configuration.BitcoinCrisisProtectionEnabled OrElse
           Not _bitcoinCrisisActive OrElse currentCandle Is Nothing Then
            status.IsCrisisActive = _bitcoinCrisisActive
            Return
        End If

        Dim currentDayUtc = currentCandle.TimestampUtc.ToUniversalTime().Date
        If _bitcoinCrisisDayUtc <> DateTime.MinValue AndAlso
           currentDayUtc > _bitcoinCrisisDayUtc.Date Then
            ResetBitcoinCrisisLocked()
            status.IsCrisisActive = False
            status.IsPaused = _bitcoinFlushPausedUntilUtc > nowUtc
            status.Reason = "modo crise BTC encerrado pela virada do dia."
            Return
        End If

        If currentCandle.Low > 0D Then
            _bitcoinCrisisLowestPrice = If(
                _bitcoinCrisisLowestPrice > 0D,
                Math.Min(_bitcoinCrisisLowestPrice, currentCandle.Low),
                currentCandle.Low)
        End If

        If _bitcoinReversalConfirmed Then
            ResetBitcoinCrisisLocked()
            status.IsCrisisActive = False
            status.IsPaused = _bitcoinFlushPausedUntilUtc > nowUtc
            status.Reason =
                "modo crise BTC encerrado: região de fundo confirmada no semanal/mensal, " &
                "quebra diária de estrutura e volume comprador confirmados."
            _simulationLastAction = "Proteção BTC: " & status.Reason
            Return
        End If

        status.IsCrisisActive = True
        status.IsPaused = True
        status.Reason =
            "modo crise BTC ativo; aguardando região de fundo semanal/mensal, " &
            "quebra diária de estrutura e volume comprador."
    End Sub

    Public Function ProcessBitcoinCandle(
        interval As String,
        candleStartUtc As DateTime,
        openPrice As Decimal,
        highPrice As Decimal,
        lowPrice As Decimal,
        closePrice As Decimal,
        volume As Decimal,
        isClosed As Boolean,
        Optional observedAtUtc As DateTime? = Nothing) As SpotBotBitcoinFlushStatus

        Dim normalizedInterval = interval?.Trim().ToLowerInvariant()
        If (normalizedInterval <> "1m" AndAlso normalizedInterval <> "1d") OrElse
           openPrice <= 0D OrElse highPrice <= 0D OrElse lowPrice <= 0D OrElse
           closePrice <= 0D OrElse (normalizedInterval = "1m" AndAlso Not isClosed) Then
            Return Nothing
        End If

        Dim nowUtc = If(observedAtUtc, DateTime.UtcNow)
        SyncLock _sync
            If normalizedInterval = "1d" Then
                Return ProcessBitcoinDailyCandleLocked(
                    candleStartUtc,
                    openPrice,
                    highPrice,
                    lowPrice,
                    closePrice,
                    volume,
                    isClosed,
                    nowUtc)
            End If

            Dim status As New SpotBotBitcoinFlushStatus With {
                .CurrentPrice = closePrice,
                .IsCrisisActive = _bitcoinCrisisActive}

            Dim monitoringHandbrake = _riskBrakeState = SpotBotRiskBrakeState.HardStop AndAlso Not _running
            If Not _running AndAlso Not monitoringHandbrake Then
                Return status
            End If

            Dim candleTimestamp = If(
                candleStartUtc.Kind = DateTimeKind.Unspecified,
                DateTime.SpecifyKind(candleStartUtc, DateTimeKind.Utc),
                candleStartUtc.ToUniversalTime())
            Dim candle = New SpotBotPricePoint(
                candleTimestamp,
                closePrice,
                openPrice,
                highPrice,
                lowPrice,
                Math.Max(0D, volume))

            If _bitcoinFlushCandleHistory.Count > 0 AndAlso
               _bitcoinFlushCandleHistory(_bitcoinFlushCandleHistory.Count - 1).TimestampUtc = candle.TimestampUtc Then
                _bitcoinFlushCandleHistory(_bitcoinFlushCandleHistory.Count - 1) = candle
            Else
                _bitcoinFlushCandleHistory.Add(candle)
            End If

            Dim maximumHistory = Math.Max(
                60,
                Math.Max(
                    _configuration.BitcoinFlushLookbackMinutes + _configuration.BitcoinFlushVolumeLookback + 5,
                    _configuration.MaximumPriceHistory))
            If _bitcoinFlushCandleHistory.Count > maximumHistory Then
                _bitcoinFlushCandleHistory.RemoveRange(
                    0,
                    _bitcoinFlushCandleHistory.Count - maximumHistory)
            End If

            Dim reversalPending = Not _bitcoinReversalConfirmed
            status.IsPaused = status.IsCrisisActive OrElse
                              reversalPending OrElse
                              _bitcoinFlushPausedUntilUtc > nowUtc
            status.PauseUntilUtc = _bitcoinFlushPausedUntilUtc
            If reversalPending AndAlso Not status.IsCrisisActive Then
                status.Reason =
                    "aguardando região de fundo semanal/mensal, quebra diária de estrutura " &
                    "e volume comprador."
            End If
            If _bitcoinFlushCandleHistory.Count <
               Math.Max(2, _configuration.BitcoinFlushLookbackMinutes) +
               Math.Max(5, _configuration.BitcoinFlushVolumeLookback) + 1 Then
                If status.IsCrisisActive Then
                    ' O modo crise não depende de um timer fixo.
                    Return status
                ElseIf status.IsPaused Then
                    If Not reversalPending Then
                        status.Reason = $"proteção BTC ativa até {_bitcoinFlushPausedUntilUtc.ToLocalTime():HH:mm:ss}"
                    End If
                End If
                Return status
            End If

            Dim currentIndex = _bitcoinFlushCandleHistory.Count - 1
            Dim lookback = Math.Max(2, _configuration.BitcoinFlushLookbackMinutes)
            Dim referenceIndex = currentIndex - lookback
            Dim referenceCandle = _bitcoinFlushCandleHistory(referenceIndex)
            Dim currentCandle = _bitcoinFlushCandleHistory(currentIndex)
            If referenceCandle.Close <= 0D OrElse currentCandle.Close <= 0D Then Return status

            status.DropPercent = Math.Max(
                0D,
                (referenceCandle.Close - currentCandle.Close) / referenceCandle.Close * 100D)
            status.CandleDropPercent = If(
                currentCandle.Open <= 0D,
                0D,
                Math.Max(0D, (currentCandle.Open - currentCandle.Close) / currentCandle.Open * 100D))

            Dim volumeLookback = Math.Max(5, _configuration.BitcoinFlushVolumeLookback)
            Dim volumeStart = Math.Max(0, currentIndex - volumeLookback)
            Dim previousVolumes = _bitcoinFlushCandleHistory.
                Skip(volumeStart).
                Take(currentIndex - volumeStart).
                Where(Function(item) item.Volume > 0D).
                Select(Function(item) item.Volume).
                ToList()
            If previousVolumes.Count = 0 OrElse currentCandle.Volume <= 0D Then
                If status.IsCrisisActive Then
                    Return status
                ElseIf status.IsPaused Then
                    status.Reason = $"proteção BTC ativa até {_bitcoinFlushPausedUntilUtc.ToLocalTime():HH:mm:ss}"
                End If
                Return status
            End If

            Dim averageVolume = previousVolumes.Average()
            status.VolumeRatio = If(averageVolume <= 0D, 0D, currentCandle.Volume / averageVolume)
            Dim volumeConfirmed = status.VolumeRatio >= Math.Max(1.1D, _configuration.BitcoinFlushVolumeMultiplier)
            Dim dropConfirmed = status.DropPercent >= Math.Max(0.1D, _configuration.BitcoinFlushDropPercent)
            Dim candleConfirmed = status.CandleDropPercent >= Math.Max(0.1D, _configuration.BitcoinFlushCandleDropPercent)
            Dim flushDetected = _configuration.BitcoinFlushProtectionEnabled AndAlso
                                currentCandle.IsBearish AndAlso
                                volumeConfirmed AndAlso
                                (dropConfirmed OrElse candleConfirmed)

            If flushDetected Then
                Dim wasPaused = status.IsPaused
                Dim pauseMinutes = Math.Max(1D, _configuration.BitcoinFlushPauseMinutes)
                Dim nextPauseUntil = nowUtc.AddMinutes(CDbl(pauseMinutes))
                If nextPauseUntil > _bitcoinFlushPausedUntilUtc Then _bitcoinFlushPausedUntilUtc = nextPauseUntil
                status.IsPaused = True
                status.PauseUntilUtc = _bitcoinFlushPausedUntilUtc
                status.NewFlushDetected = Not wasPaused
                status.Reason =
                    $"flush BTC: queda {status.DropPercent:0.##}%/{status.CandleDropPercent:0.##}% " &
                    $"com volume {status.VolumeRatio:0.##}x; novas entradas pausadas até " &
                    $"{_bitcoinFlushPausedUntilUtc.ToLocalTime():HH:mm:ss}"
                _simulationLastAction = "Proteção BTC: " & status.Reason
                Return status
            End If

            If status.IsCrisisActive Then
                Return status
            ElseIf status.IsPaused Then
                If Not reversalPending Then
                    status.Reason = $"proteção BTC ativa até {_bitcoinFlushPausedUntilUtc.ToLocalTime():HH:mm:ss}"
                End If
            End If
            Return status
        End SyncLock
    End Function

    ''' <summary>
    ''' Observa a recuperação do BTC enquanto o Handbrake está ativo e retoma
    ''' automaticamente somente após uma recuperação confirmada.
    ''' </summary>
    Public Function TryAutoResumeAfterBitcoinRecovery(Optional observedAtUtc As DateTime? = Nothing) As Boolean
        Dim resumed = False
        Dim runId As Long = 0
        Dim snapshot As SpotBotSimulationSnapshot = Nothing

        SyncLock _sync
            If _riskBrakeState <> SpotBotRiskBrakeState.HardStop OrElse _running Then
                Return False
            End If

            If Not _bitcoinReversalConfirmed Then
                _simulationLastAction =
                    "HANDBRAKE: aguardando região de fundo semanal/mensal, " &
                    "quebra diária de estrutura e volume comprador."
                Return False
            End If

            If _bitcoinCrisisActive OrElse
               _bitcoinFlushPausedUntilUtc > If(observedAtUtc, DateTime.UtcNow) OrElse
               _bitcoinDailyCandleHistory.Count = 0 Then
                Return False
            End If

            ResumeAfterHandbrakeLocked("automaticamente após recuperação confirmada do BTC", activateNow:=True)
            _simulationLastAction =
                "HANDBRAKE: BTC recuperado após confirmação diária; execução retomada automaticamente."
            resumed = True
            runId = _activeRunId
            snapshot = BuildSimulationSnapshotLocked(_configuration)
        End SyncLock

        If Not resumed Then Return False

        If runId > 0 AndAlso snapshot IsNot Nothing Then
            Try
                SpotTradeBotRepository.UpdateRun(runId, snapshot, "RUNNING")
                SpotTradeBotRepository.SaveOpenPositions(runId, GetOpenPositions())
            Catch ex As Exception
                Debug.WriteLine("Erro persistindo retomada automática do Handbrake: " & ex.Message)
            End Try
        End If

        RaiseEvent SimulationUpdated(Me, New SpotBotSimulationEventArgs(snapshot))
        Return True
    End Function

    Private Function ProcessBitcoinDailyCandleLocked(
        candleStartUtc As DateTime,
        openPrice As Decimal,
        highPrice As Decimal,
        lowPrice As Decimal,
        closePrice As Decimal,
        volume As Decimal,
        isClosed As Boolean,
        nowUtc As DateTime) As SpotBotBitcoinFlushStatus

        Dim status As New SpotBotBitcoinFlushStatus With {
            .CurrentPrice = closePrice}

        If Not _running AndAlso _riskBrakeState <> SpotBotRiskBrakeState.HardStop Then
            Return status
        End If

        If Not isClosed Then Return status

        Dim trackDailyContext = _configuration.BitcoinFlushProtectionEnabled OrElse
                                _configuration.BitcoinDailyProtectionEnabled OrElse
                                _configuration.BitcoinCrisisProtectionEnabled OrElse
                                _configuration.GridV2BtcMildDeclineEnabled
        If Not trackDailyContext Then Return status

        Dim candleTimestamp = If(
            candleStartUtc.Kind = DateTimeKind.Unspecified,
            DateTime.SpecifyKind(candleStartUtc, DateTimeKind.Utc),
            candleStartUtc.ToUniversalTime())
        Dim candle = New SpotBotPricePoint(
            candleTimestamp,
            closePrice,
            openPrice,
            highPrice,
            lowPrice,
            Math.Max(0D, volume))

        If _bitcoinDailyCandleHistory.Count > 0 AndAlso
           _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 1).TimestampUtc = candle.TimestampUtc Then
            _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 1) = candle
        Else
            _bitcoinDailyCandleHistory.Add(candle)
        End If

        Dim dailyHistoryLimit = Math.Max(30, Math.Min(365, _configuration.MaximumPriceHistory))
        If _bitcoinDailyCandleHistory.Count > dailyHistoryLimit Then
            _bitcoinDailyCandleHistory.RemoveRange(
                0,
                _bitcoinDailyCandleHistory.Count - dailyHistoryLimit)
        End If

        UpdateBitcoinReversalTrackingLocked(candle)
        status.IsCrisisActive = _bitcoinCrisisActive
        status.IsPaused = _bitcoinCrisisActive OrElse
                          Not _bitcoinReversalConfirmed OrElse
                          _bitcoinFlushPausedUntilUtc > nowUtc
        status.PauseUntilUtc = _bitcoinFlushPausedUntilUtc
        If Not _bitcoinReversalConfirmed AndAlso Not status.IsCrisisActive Then
            status.Reason =
                "aguardando região de fundo semanal/mensal, quebra diária de estrutura " &
                "e volume comprador."
        End If
        If _bitcoinDailyCandleHistory.Count < 2 Then
            If status.IsCrisisActive Then
                status.Reason = "modo crise BTC ativo; aguardando região de fundo semanal/mensal e confirmação diária."
            ElseIf status.IsPaused Then
                If _bitcoinReversalConfirmed Then
                    status.Reason = $"proteção BTC ativa até {_bitcoinFlushPausedUntilUtc.ToLocalTime():HH:mm:ss}"
                End If
            End If
            Return status
        End If

        Dim currentCandle = _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 1)
        Dim referenceCandle = _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 2)
        If referenceCandle.Close <= 0D OrElse currentCandle.Close <= 0D Then Return status

        status.DailyDropPercent = Math.Max(
            0D,
            (referenceCandle.Close - currentCandle.Close) / referenceCandle.Close * 100D)
        status.DailyDrawdownPercent = Math.Max(
            0D,
            (currentCandle.High - currentCandle.Close) / currentCandle.High * 100D)
        status.DailyRangePercent = If(
            currentCandle.Low <= 0D,
            0D,
            (currentCandle.High - currentCandle.Low) / currentCandle.Low * 100D)

        Dim crisisReason As String = Nothing
        Dim crisisActive = UpdateBitcoinCrisisFromDailyCandleLocked(
            currentCandle,
            referenceCandle,
            _configuration,
            nowUtc,
            crisisReason)
        UpdateBitcoinCrisisRecoveryLocked(currentCandle, nowUtc, _configuration, status)
        crisisActive = _bitcoinCrisisActive
        If crisisActive Then
            status.IsCrisisActive = True
            status.IsPaused = True
            status.Reason = If(
                String.IsNullOrWhiteSpace(crisisReason),
                "modo crise BTC ativo; aguardando região de fundo semanal/mensal e confirmação diária.",
                crisisReason)
            status.NewFlushDetected = Not String.IsNullOrWhiteSpace(crisisReason)
            If status.NewFlushDetected Then
                _simulationLastAction = "Proteção BTC: " & status.Reason
            End If
            Return status
        End If

        ' O regime BTC Leve Queda pode consumir o histórico diário mesmo
        ' quando a proteção diária estiver desligada; nesse caso não deve
        ' acionar pausa global, apenas alimentar o filtro da estratégia.
        If Not _configuration.BitcoinDailyProtectionEnabled Then Return status

        Dim dropThreshold = Math.Max(0.1D, _configuration.BitcoinDailyDropPercent)
        Dim drawdownThreshold = Math.Max(0.1D, _configuration.BitcoinDailyDrawdownPercent)
        Dim dailyProtectionTriggered = currentCandle.IsBearish AndAlso
                                        (status.DailyDropPercent >= dropThreshold OrElse
                                         status.DailyDrawdownPercent >= drawdownThreshold)

        If dailyProtectionTriggered Then
            Dim pauseMinutes = Math.Max(1D, _configuration.BitcoinFlushPauseMinutes)
            Dim canExtendPause = _bitcoinDailyLastPauseUtc = DateTime.MinValue OrElse
                                 _bitcoinDailyLastPauseUtc.AddMinutes(CDbl(pauseMinutes)) <= nowUtc
            If canExtendPause Then
                Dim wasPaused = _bitcoinFlushPausedUntilUtc > nowUtc
                Dim nextPauseUntil = nowUtc.AddMinutes(CDbl(pauseMinutes))
                If nextPauseUntil > _bitcoinFlushPausedUntilUtc Then _bitcoinFlushPausedUntilUtc = nextPauseUntil
                _bitcoinDailyLastPauseUtc = nowUtc
                status.NewFlushDetected = Not wasPaused
            End If

            status.IsPaused = _bitcoinFlushPausedUntilUtc > nowUtc
            status.PauseUntilUtc = _bitcoinFlushPausedUntilUtc
            status.Reason =
                $"proteção diária BTC: queda {status.DailyDropPercent:0.##}% " &
                $"e drawdown da máxima {status.DailyDrawdownPercent:0.##}% " &
                $"(amplitude {status.DailyRangePercent:0.##}%); novas entradas pausadas até " &
                $"{_bitcoinFlushPausedUntilUtc.ToLocalTime():HH:mm:ss}"
            _simulationLastAction = "Proteção BTC: " & status.Reason
            Return status
        End If

        If status.IsPaused Then
            status.Reason = $"proteção BTC ativa até {_bitcoinFlushPausedUntilUtc.ToLocalTime():HH:mm:ss}"
        Else
            _bitcoinDailyLastPauseUtc = DateTime.MinValue
        End If

        Return status
    End Function

    Public Function ProcessPrice(
        symbol As String,
        price As Decimal,
        Optional timestampUtc As DateTime = Nothing,
        Optional quoteVolume24h As Decimal = 0D,
        Optional candleVolume As Decimal = 0D,
        Optional executionSnapshot As SpotBotExecutionSnapshot = Nothing) As SpotBotSignal

        Dim normalizedSymbol = NormalizeSymbol(symbol)
        If String.IsNullOrWhiteSpace(normalizedSymbol) OrElse price <= 0D Then
            Return Nothing
        End If

        Dim observedAt = timestampUtc
        If observedAt = DateTime.MinValue Then
            observedAt = DateTime.UtcNow
        ElseIf observedAt.Kind = DateTimeKind.Unspecified Then
            observedAt = DateTime.SpecifyKind(observedAt, DateTimeKind.Utc)
        End If

        Dim history As List(Of SpotBotPricePoint) = Nothing
        Dim rsiHistory As List(Of SpotBotPricePoint) = Nothing
        Dim bollingerHistory As List(Of SpotBotPricePoint) = Nothing
        Dim valueZoneM2History As List(Of SpotBotPricePoint) = Nothing
        Dim valueZoneM5History As List(Of SpotBotPricePoint) = Nothing
        Dim gridRegimeM15History As List(Of SpotBotPricePoint) = Nothing
        Dim gridMacroH1History As List(Of SpotBotPricePoint) = Nothing
        Dim rsiPriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim bollingerPriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim wavePriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim valueZoneM2PriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim valueZoneM5PriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim gridRegimeM15PriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim gridMacroH1PriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim bitcoinDailyPriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = Array.Empty(Of SpotBotPricePoint)()
        Dim rsiClosedCandle As SpotBotPricePoint = Nothing
        Dim bollingerClosedCandle As SpotBotPricePoint = Nothing
        Dim waveClosedCandle As SpotBotPricePoint = Nothing
        Dim closedCandle As SpotBotPricePoint = Nothing
        Dim candleClosed As Boolean
        Dim bollingerCandleClosed As Boolean
        Dim waveCandleClosed As Boolean
        Dim valueZoneM1CandleClosed As Boolean
        Dim valueZoneM2CandleClosed As Boolean
        Dim valueZoneM5CandleClosed As Boolean
        Dim gridRegimeM15CandleClosed As Boolean
        Dim gridMacroH1CandleClosed As Boolean
        Dim valueZoneM2ClosedCandle As SpotBotPricePoint = Nothing
        Dim valueZoneM5ClosedCandle As SpotBotPricePoint = Nothing
        Dim enabledStrategies As List(Of SpotBotStrategyKind)
        Dim configurationSnapshot As SpotBotConfiguration
        Dim activeRunId As Long
        Dim bitcoinFlushPaused As Boolean
        Dim riskBrakeBlocked As Boolean
        Dim riskBrakeCandidate As SpotBotSignal = Nothing

        SyncLock _sync
            _lastCompletedTrades.Clear()
            If Not _running Then Return Nothing
            If Not _marketDataAvailable Then
                _simulationLastAction = "MERCADO offline: cotação ignorada"
                Return Nothing
            End If

            If Not _priceHistory.TryGetValue(normalizedSymbol, history) Then
                history = New List(Of SpotBotPricePoint)()
                _priceHistory(normalizedSymbol) = history
            End If

            history.Add(New SpotBotPricePoint(observedAt, price, volume:=quoteVolume24h))
            Dim maximum = Math.Max(30, _configuration.MaximumPriceHistory)
            If history.Count > maximum Then
                history.RemoveRange(0, history.Count - maximum)
            End If

            enabledStrategies = _configuration.EnabledStrategies.ToList()
            Dim gridPositionForStops As SimulationPosition = Nothing
            Dim hasGridPositionForStops = _simulationPositions.TryGetValue(normalizedSymbol, gridPositionForStops) AndAlso
                                          gridPositionForStops IsNot Nothing AndAlso
                                          gridPositionForStops.GridManaged
            If enabledStrategies.Contains(SpotBotStrategyKind.Rsi) OrElse
               enabledStrategies.Contains(SpotBotStrategyKind.ValueZonePullback) OrElse
               enabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
               hasGridPositionForStops Then
                rsiHistory = GetOrCreateRsiCandleHistory(normalizedSymbol)
                valueZoneM1CandleClosed = UpdateRsiCandle(
                    normalizedSymbol,
                    observedAt,
                    price,
                    rsiHistory,
                    rsiClosedCandle,
                    candleVolume)
                candleClosed = valueZoneM1CandleClosed
                rsiPriceSnapshot = rsiHistory.ToArray()
            End If

            If enabledStrategies.Contains(SpotBotStrategyKind.BollingerMeanReversion) OrElse
               enabledStrategies.Contains(SpotBotStrategyKind.BaseOriginalProtected) OrElse
               enabledStrategies.Contains(SpotBotStrategyKind.BnfContrarian) Then
                bollingerHistory = GetOrCreateBollingerCandleHistory(normalizedSymbol)
                bollingerCandleClosed = UpdateBollingerCandle(
                    normalizedSymbol,
                    observedAt,
                    price,
                    bollingerHistory,
                    bollingerClosedCandle,
                    candleVolume)
                bollingerPriceSnapshot = bollingerHistory.ToArray()
                candleClosed = candleClosed OrElse bollingerCandleClosed
            End If

            If enabledStrategies.Contains(SpotBotStrategyKind.WavePullback) OrElse
               enabledStrategies.Contains(SpotBotStrategyKind.BreakoutRetest) Then
                Dim waveHistory = GetOrCreateWaveCandleHistory(normalizedSymbol)
                waveCandleClosed = UpdateWaveCandle(
                    normalizedSymbol,
                    observedAt,
                    price,
                    waveHistory,
                    waveClosedCandle,
                    _configuration.BollingerCandleMinutes,
                    candleVolume)
                wavePriceSnapshot = waveHistory.ToArray()
                candleClosed = candleClosed OrElse waveCandleClosed
            End If

            If enabledStrategies.Contains(SpotBotStrategyKind.ValueZonePullback) OrElse
               enabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
               hasGridPositionForStops Then
                valueZoneM2History = GetOrCreateValueZoneCandleHistory(normalizedSymbol, 2)
                valueZoneM5History = GetOrCreateValueZoneCandleHistory(normalizedSymbol, 5)
                valueZoneM2CandleClosed = UpdateValueZoneCandle(
                    normalizedSymbol,
                    observedAt,
                    price,
                    valueZoneM2History,
                    valueZoneM2ClosedCandle,
                    2,
                    candleVolume)
                valueZoneM5CandleClosed = UpdateValueZoneCandle(
                    normalizedSymbol,
                    observedAt,
                    price,
                    valueZoneM5History,
                    valueZoneM5ClosedCandle,
                    5,
                    candleVolume)
                valueZoneM2PriceSnapshot = valueZoneM2History.ToArray()
                valueZoneM5PriceSnapshot = valueZoneM5History.ToArray()
                candleClosed = candleClosed OrElse valueZoneM2CandleClosed OrElse valueZoneM5CandleClosed
            End If

            If enabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) OrElse hasGridPositionForStops Then
                gridRegimeM15History = GetOrCreateGridTimeframeCandleHistory(normalizedSymbol, 15)
                Dim gridRegimeClosedCandle As SpotBotPricePoint = Nothing
                gridRegimeM15CandleClosed = UpdateGridTimeframeCandle(
                    normalizedSymbol,
                    observedAt,
                    price,
                    gridRegimeM15History,
                    gridRegimeClosedCandle,
                    15,
                    candleVolume)
                gridRegimeM15PriceSnapshot = gridRegimeM15History.ToArray()
                candleClosed = candleClosed OrElse gridRegimeM15CandleClosed

                If _configuration.GridV2MacroFilterEnabled Then
                    gridMacroH1History = GetOrCreateGridTimeframeCandleHistory(normalizedSymbol, 60)
                    Dim gridMacroClosedCandle As SpotBotPricePoint = Nothing
                    gridMacroH1CandleClosed = UpdateGridTimeframeCandle(
                        normalizedSymbol,
                        observedAt,
                        price,
                        gridMacroH1History,
                        gridMacroClosedCandle,
                        60,
                        candleVolume)
                    gridMacroH1PriceSnapshot = gridMacroH1History.ToArray()
                    candleClosed = candleClosed OrElse gridMacroH1CandleClosed
                End If
            End If

            closedCandle = If(rsiClosedCandle, If(bollingerClosedCandle, waveClosedCandle))

            configurationSnapshot = CopyConfiguration(_configuration)
            bitcoinDailyPriceSnapshot = _bitcoinDailyCandleHistory.ToArray()
            Dim markedPosition As SimulationPosition = Nothing
            If _simulationPositions.TryGetValue(normalizedSymbol, markedPosition) AndAlso markedPosition IsNot Nothing Then
                markedPosition.LastPrice = price
                markedPosition.HighestPrice = Math.Max(markedPosition.HighestPrice, price)
            End If
            UpdateRiskBrakeBlockedCandidatePriceLocked(normalizedSymbol, price)
            UpdateRiskBrakeStateLocked(observedAt, configurationSnapshot)
            riskBrakeBlocked = IsRiskBrakeEntryBlockedLocked(observedAt)
            activeRunId = _activeRunId
            bitcoinFlushPaused = IsBitcoinProtectionBlockingEntriesLocked(observedAt)
        End SyncLock

        If enabledStrategies.Count = 0 Then Return Nothing

        Dim priceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = history.ToArray()
        Dim gridEvaluation = rsiPriceSnapshot.ToList()
        If gridEvaluation.Count > 0 Then
            ' O Grid V2 calcula a entrada em candles de 1 minuto. A rejeição
            ' é confirmada separadamente no 5m e o regime estrutural fica no
            ' 15m; o ponto atual serve somente para testar o toque intrabar.
            gridEvaluation.Add(New SpotBotPricePoint(observedAt, price, volume:=quoteVolume24h))
        Else
            gridEvaluation = priceSnapshot.ToList()
        End If
        Dim gridPriceSnapshot As IReadOnlyList(Of SpotBotPricePoint) = gridEvaluation
        Dim strategySignals As New List(Of SpotBotStrategySignal)()

        For Each kind In enabledStrategies
            Dim strategy As ISpotBotStrategy = Nothing
            SyncLock _sync
                _strategies.TryGetValue(kind, strategy)
            End SyncLock

            If strategy IsNot Nothing Then
                Dim strategyPrices As IReadOnlyList(Of SpotBotPricePoint) = priceSnapshot
                If kind = SpotBotStrategyKind.Rsi Then
                    strategyPrices = rsiPriceSnapshot
                ElseIf kind = SpotBotStrategyKind.GridAdaptive Then
                    strategyPrices = gridPriceSnapshot
                ElseIf kind = SpotBotStrategyKind.BollingerMeanReversion OrElse
                       kind = SpotBotStrategyKind.BaseOriginalProtected OrElse
                       kind = SpotBotStrategyKind.BnfContrarian Then
                    Dim bollingerEvaluation = bollingerPriceSnapshot.ToList()
                    If bollingerEvaluation.Count > 0 Then
                        ' O candle em formação representa o preço atual. A
                        ' estratégia só usa candles fechados para a banda, mas
                        ' aceita o rompimento intrabar do extremo marcado.
                        bollingerEvaluation.Add(New SpotBotPricePoint(observedAt, price))
                    End If
                    strategyPrices = bollingerEvaluation
                End If

                Dim strategySignal As SpotBotStrategySignal
                If kind = SpotBotStrategyKind.GridAdaptive Then
                    Dim trendFilterStrategy = TryCast(strategy, ISpotBotTrendFilterStrategy)
                    If trendFilterStrategy IsNot Nothing Then
                        If configurationSnapshot.GridV2BtcMildDeclineEnabled Then
                            Dim bitcoinTrendStrategy = TryCast(strategy, ISpotBotBitcoinTrendFilterStrategy)
                            If bitcoinTrendStrategy IsNot Nothing Then
                                strategySignal = bitcoinTrendStrategy.EvaluateWithTrendAndBitcoinContext(
                                    normalizedSymbol,
                                    strategyPrices,
                                    valueZoneM5PriceSnapshot,
                                    gridRegimeM15PriceSnapshot,
                                    gridMacroH1PriceSnapshot,
                                    rsiPriceSnapshot,
                                    valueZoneM2PriceSnapshot,
                                    bitcoinDailyPriceSnapshot,
                                    configurationSnapshot)
                            Else
                                strategySignal = trendFilterStrategy.EvaluateWithTrend(
                                    normalizedSymbol,
                                    strategyPrices,
                                    valueZoneM5PriceSnapshot,
                                    gridRegimeM15PriceSnapshot,
                                    gridMacroH1PriceSnapshot,
                                    configurationSnapshot)
                            End If
                        Else
                            strategySignal = trendFilterStrategy.EvaluateWithTrend(
                                normalizedSymbol,
                                strategyPrices,
                                valueZoneM5PriceSnapshot,
                                gridRegimeM15PriceSnapshot,
                                gridMacroH1PriceSnapshot,
                                configurationSnapshot)
                        End If
                    Else
                        strategySignal = strategy.Evaluate(normalizedSymbol, strategyPrices, configurationSnapshot)
                    End If
                ElseIf kind = SpotBotStrategyKind.ValueZonePullback Then
                    If Not valueZoneM1CandleClosed Then Continue For
                    Dim multiTimeframeStrategy = TryCast(strategy, ISpotBotMultiTimeframeStrategy)
                    If multiTimeframeStrategy Is Nothing Then Continue For
                    strategySignal = multiTimeframeStrategy.EvaluateMultiTimeframe(
                        normalizedSymbol,
                        rsiPriceSnapshot,
                        valueZoneM2PriceSnapshot,
                        valueZoneM5PriceSnapshot,
                        configurationSnapshot)
                ElseIf kind = SpotBotStrategyKind.WavePullback OrElse
                   kind = SpotBotStrategyKind.BreakoutRetest Then
                    If Not waveCandleClosed Then Continue For
                    Dim candleStrategy = TryCast(strategy, ISpotBotCandleStrategy)
                    If candleStrategy Is Nothing Then Continue For
                    strategySignal = candleStrategy.EvaluateCandles(
                        normalizedSymbol,
                        wavePriceSnapshot,
                        configurationSnapshot)
                Else
                    strategySignal = strategy.Evaluate(normalizedSymbol, strategyPrices, configurationSnapshot)
                End If
                If strategySignal IsNot Nothing Then
                    strategySignals.Add(strategySignal)
                    If kind = SpotBotStrategyKind.GridAdaptive Then
                        Dim diagnostic As String = Nothing
                        If bitcoinFlushPaused Then
                            diagnostic = "Proteção BTC"
                        ElseIf strategySignal.Direction = SpotBotSignalDirection.Hold Then
                            Dim reason = strategySignal.Reason
                            If reason.Contains("histórico") OrElse reason.Contains("aguardando candles") Then
                                diagnostic = "Histórico insuficiente"
                            ElseIf reason.Contains("stop dinâmico") Then
                                diagnostic = "Stop dinâmico"
                            ElseIf reason.Contains("suporte próximo") Then
                                diagnostic = "Suporte próximo"
                            ElseIf reason.Contains("filtro macro 1h") Then
                                diagnostic = "Filtro macro 1h"
                            ElseIf reason.Contains("rompimento da faixa") Then
                                diagnostic = "Rompimento da faixa"
                            ElseIf reason.Contains("pausada") Then
                                diagnostic = "Regime 15m"
                            Else
                                diagnostic = "Sem gatilho de entrada"
                            End If
                        End If
                        If diagnostic IsNot Nothing Then
                            SyncLock _sync
                                RecordGridDiagnosticLocked(normalizedSymbol, observedAt, diagnostic)
                            End SyncLock
                        End If
                    End If
                End If
            End If
        Next

        Dim signal As SpotBotSignal = Nothing
        If Not bitcoinFlushPaused Then
            Dim combinedSignal = CombineSignals(normalizedSymbol, price, observedAt, strategySignals, configurationSnapshot)
            If riskBrakeBlocked Then
                riskBrakeCandidate = combinedSignal
            Else
                signal = combinedSignal
            End If
        End If
        Dim acceptedSignal As SpotBotSignal = Nothing

        If riskBrakeBlocked AndAlso
           riskBrakeCandidate IsNot Nothing AndAlso
           riskBrakeCandidate.Direction = SpotBotSignalDirection.Buy Then
            SyncLock _sync
                RegisterRiskBrakeBlockedEntryLocked(
                    normalizedSymbol,
                    price,
                    observedAt,
                    riskBrakeCandidate,
                    configurationSnapshot)
            End SyncLock
        End If

        If signal IsNot Nothing AndAlso signal.Direction <> SpotBotSignalDirection.Hold Then
            Dim cooldownKey = $"{normalizedSymbol}|{signal.Direction}"
            Dim cooldownBlocked = False

            SyncLock _sync
                If signal.Direction = SpotBotSignalDirection.Buy AndAlso
                   IsRiskBrakeEntryBlockedLocked(observedAt) Then
                    cooldownBlocked = True
                End If

                Dim previousSignalAt As DateTime
                cooldownBlocked = cooldownBlocked OrElse
                                  (_lastSignals.TryGetValue(cooldownKey, previousSignalAt) AndAlso
                                  observedAt >= previousSignalAt AndAlso
                                  observedAt - previousSignalAt < configurationSnapshot.Cooldown
                                  )

                If Not cooldownBlocked AndAlso signal.Direction = SpotBotSignalDirection.Buy Then
                    Dim lastExitAt As DateTime
                    Dim postExitCooldown = TimeSpan.FromMinutes(
                        CDbl(Math.Max(0D, configurationSnapshot.PostExitCooldownMinutes)))
                    cooldownBlocked = postExitCooldown > TimeSpan.Zero AndAlso
                                      _lastExits.TryGetValue(normalizedSymbol, lastExitAt) AndAlso
                                      observedAt >= lastExitAt AndAlso
                                      observedAt - lastExitAt < postExitCooldown
                End If

                If Not cooldownBlocked AndAlso signal.Direction = SpotBotSignalDirection.Buy AndAlso signal.GridManaged Then
                    Dim blockedUntilUtc As DateTime
                    If _gridBlockedUntilUtc.TryGetValue(normalizedSymbol, blockedUntilUtc) Then
                        If observedAt < blockedUntilUtc Then
                            cooldownBlocked = True
                            RecordGridDiagnosticLocked(normalizedSymbol, observedAt, "Pausa após stops")
                            Dim consecutiveStops = 0
                            _gridConsecutiveStops.TryGetValue(normalizedSymbol, consecutiveStops)
                            Debug.WriteLine($"[GRID V2] Reentrada bloqueada em {normalizedSymbol}: {consecutiveStops} stops consecutivos; bloqueio até {blockedUntilUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}.")
                        Else
                            _gridBlockedUntilUtc.Remove(normalizedSymbol)
                        End If
                    End If

                    If Not cooldownBlocked Then
                        Dim emergencyUtc As DateTime
                        Dim recoveryEntryPrice As Decimal
                        If configurationSnapshot.GridStrongEmergencyReentry AndAlso signal.GridBuyLevel > 0D AndAlso
                           _gridEmergencyExits.TryGetValue(normalizedSymbol, emergencyUtc) Then
                            cooldownBlocked = Not HasEmergencyRecovery(valueZoneM5PriceSnapshot.LastOrDefault(), emergencyUtc,
                                                                      observedAt, signal.GridBuyLevel, price)
                            If Not cooldownBlocked Then
                                _gridEmergencyExits.Remove(normalizedSymbol)
                                _gridRecoveryEntryPrices.Remove(normalizedSymbol)
                            End If
                        ElseIf _gridRecoveryEntryPrices.TryGetValue(normalizedSymbol, recoveryEntryPrice) Then
                            If IsGridRecoveryConfirmed(price, rsiPriceSnapshot) Then
                                _gridRecoveryEntryPrices.Remove(normalizedSymbol)
                            Else
                                cooldownBlocked = True
                            End If
                        End If
                        If cooldownBlocked Then RecordGridDiagnosticLocked(normalizedSymbol, observedAt, "Recuperação após stop")
                    End If
                End If

                If Not cooldownBlocked Then
                    Dim existingPosition As SimulationPosition = Nothing
                    Dim hasPosition = _simulationPositions.TryGetValue(normalizedSymbol, existingPosition) AndAlso
                                      existingPosition IsNot Nothing AndAlso
                                      existingPosition.Quantity > 0D

                    ' O filtro de lucro líquido vale somente para a abertura de
                    ' uma nova posição em outro ativo. Ele não bloqueia saídas
                    ' e não interfere nas compras adicionais do Grid/DCA do
                    ' ativo que já possui posição.
                    If Not cooldownBlocked AndAlso
                       signal.Direction = SpotBotSignalDirection.Buy AndAlso
                       Not hasPosition AndAlso
                       configurationSnapshot.NewPositionProfitGateEnabled Then
                        Dim freePositions = Math.Max(0, configurationSnapshot.NewPositionProfitGateFreePositions)
                        Dim openPositionCount = _simulationPositions.Values.Where(
                            Function(item) item IsNot Nothing AndAlso item.Quantity > 0D).Count()
                        If openPositionCount >= freePositions Then
                            Dim profitGateReason As String = Nothing
                            If Not AreExistingPositionsProfitableForNewPositionLocked(
                                normalizedSymbol,
                                configurationSnapshot,
                                rsiPriceSnapshot,
                                profitGateReason) Then
                                cooldownBlocked = True
                                _simulationLastAction = $"FILTRO entrada bloqueada {normalizedSymbol}: {profitGateReason} " &
                                                         $"(posições livres: {freePositions})"
                                If signal.GridBuyLevel > 0D Then RecordGridDiagnosticLocked(normalizedSymbol, observedAt, "Lucro das posições abertas")
                                Debug.WriteLine($"[FILTRO LUCRO] {_simulationLastAction}")
                            End If
                        End If
                    End If

                    ' Uma estratégia não pode alterar a posição criada pela
                    ' outra: Grid V2 administra somente posições Grid V2.
                    If hasPosition AndAlso existingPosition.GridManaged <> signal.GridManaged Then
                        cooldownBlocked = True
                    ElseIf signal.Direction = SpotBotSignalDirection.Sell AndAlso Not hasPosition Then
                        ' Venda sem posição não é uma operação válida no spot.
                        cooldownBlocked = True
                    ElseIf signal.GridManaged Then
                        Dim spacingPercent = If(signal.GridSpacingPercent > 0D,
                                                signal.GridSpacingPercent,
                                                configurationSnapshot.GridV2SpacingMinimumPercent)
                        spacingPercent = Math.Max(0.01D, spacingPercent)

                        If signal.Direction = SpotBotSignalDirection.Sell Then
                            If Not existingPosition.GridManaged Then
                                cooldownBlocked = True
                            Else
                                Dim lastEntryPrice = If(existingPosition.LastGridEntryPrice > 0D,
                                                         existingPosition.LastGridEntryPrice,
                                                         existingPosition.EntryPrice)
                                cooldownBlocked = lastEntryPrice <= 0D OrElse
                                                  price < lastEntryPrice * (1D + spacingPercent / 100D)
                            End If
                        ElseIf signal.Direction = SpotBotSignalDirection.Buy AndAlso hasPosition Then
                            If existingPosition.GridLevelCount >= Math.Max(1, configurationSnapshot.GridV2MaxLevels) Then
                                cooldownBlocked = True
                            Else
                                Dim lastEntryPrice = If(existingPosition.LastGridEntryPrice > 0D,
                                                         existingPosition.LastGridEntryPrice,
                                                         existingPosition.EntryPrice)
                                cooldownBlocked = lastEntryPrice <= 0D OrElse
                                                  price > lastEntryPrice * (1D - spacingPercent / 100D)
                            End If
                        End If
                    End If
                End If

                If Not cooldownBlocked Then
                    _lastSignals(cooldownKey) = observedAt
                    acceptedSignal = signal
                End If
            End SyncLock
        End If

        Dim executionSignal = acceptedSignal
        SyncLock _sync
            If bitcoinFlushPaused OrElse riskBrakeBlocked Then _backtestPendingEntries.Remove(normalizedSymbol)
            executionSignal = PrepareBacktestSignalForExecutionLocked(
                normalizedSymbol,
                observedAt,
                acceptedSignal)
        End SyncLock

        Dim completedTrades As New List(Of SpotBotSimulationTrade)()
        Dim automaticExit As Boolean
        Dim stopAdjusted As Boolean
        Dim buyFilled As Boolean
        Dim simulationSnapshot = ApplySimulation(
            normalizedSymbol,
            price,
            observedAt,
            executionSignal,
            configurationSnapshot,
            completedTrades,
            automaticExit,
            stopAdjusted,
            buyFilled,
            rsiPriceSnapshot,
            gridRegimeM15PriceSnapshot,
            candleVolume,
            executionSnapshot)
        SyncLock _sync
            _activeExecutionSnapshot = Nothing
            _activeCandleVolume = 0D
        End SyncLock
        SyncLock _sync
            _lastCompletedTrades.Clear()
            _lastCompletedTrades.AddRange(completedTrades)
        End SyncLock
        RaiseEvent SimulationUpdated(Me, New SpotBotSimulationEventArgs(simulationSnapshot))

        If activeRunId > 0 Then
            Try
                If candleClosed AndAlso closedCandle IsNot Nothing Then
                    SpotTradeBotRepository.SaveCandle(
                        activeRunId,
                        normalizedSymbol,
                        closedCandle.TimestampUtc,
                        closedCandle.Price,
                        closedCandle.Open,
                        closedCandle.High,
                        closedCandle.Low,
                        closedCandle.Volume)
                End If

                For Each completedTrade In completedTrades
                    If completedTrade IsNot Nothing Then
                        SpotTradeBotRepository.SaveTrade(activeRunId, completedTrade)
                    End If
                Next

                If candleClosed OrElse completedTrades.Count > 0 OrElse acceptedSignal IsNot Nothing OrElse stopAdjusted OrElse
                   simulationSnapshot.RiskBrakeState = SpotBotRiskBrakeState.HardStop Then
                    Dim runStatus = If(
                        simulationSnapshot.RiskBrakeState = SpotBotRiskBrakeState.HardStop,
                        "HANDBRAKE",
                        If(IsRunning, "RUNNING", "PAUSED"))
                    SpotTradeBotRepository.UpdateRun(activeRunId, simulationSnapshot, runStatus)
                    SpotTradeBotRepository.SaveOpenPositions(activeRunId, GetOpenPositions())
                    SpotTradeBotRepository.SaveGridGuards(activeRunId, GetGridGuardStates())
                End If
            Catch ex As Exception
                Debug.WriteLine("Erro salvando dados da simulação: " & ex.Message)
            End Try
        End If

        If automaticExit Then
            acceptedSignal = Nothing
        ElseIf buyFilled Then
            acceptedSignal = executionSignal
        ElseIf acceptedSignal IsNot Nothing AndAlso acceptedSignal.Direction = SpotBotSignalDirection.Buy AndAlso acceptedSignal.SimulationOnly Then
            acceptedSignal = Nothing
        End If

        If acceptedSignal Is Nothing Then Return Nothing

        RaiseEvent SignalGenerated(Me, New SpotBotSignalEventArgs(acceptedSignal))
        Return acceptedSignal
    End Function

    Private Shared Function IsGridRecoveryConfirmed(
        currentPrice As Decimal,
        m1Candles As IReadOnlyList(Of SpotBotPricePoint)) As Boolean

        If currentPrice <= 0D OrElse
           m1Candles Is Nothing OrElse m1Candles.Count < 3 Then
            Return False
        End If

        Dim latest = m1Candles(m1Candles.Count - 1)
        Dim previous = m1Candles(m1Candles.Count - 2)
        Dim beforePrevious = m1Candles(m1Candles.Count - 3)
        If latest Is Nothing OrElse previous Is Nothing OrElse beforePrevious Is Nothing Then Return False

        ' A recuperação é avaliada pela estrutura atual do mercado.
        If Not latest.IsBullish OrElse
           latest.Close <= previous.Close OrElse
           previous.Close <= beforePrevious.Close OrElse
           currentPrice < latest.Close Then
            Return False
        End If

        If m1Candles.Count < 9 Then Return True

        Dim ema9 = CalculateRecoveryEma(m1Candles, 9)
        Return ema9 > 0D AndAlso latest.Close > ema9
    End Function

    Private Shared Function CalculateRecoveryEma(
        candles As IReadOnlyList(Of SpotBotPricePoint),
        period As Integer) As Decimal

        If candles Is Nothing OrElse candles.Count = 0 Then Return 0D
        Dim smoothing = 2D / (period + 1D)
        Dim ema = candles(0).Close
        For index = 1 To candles.Count - 1
            ema = (candles(index).Close - ema) * smoothing + ema
        Next
        Return ema
    End Function

    Private Function PrepareBacktestSignalForExecutionLocked(
        symbol As String,
        observedAt As DateTime,
        acceptedSignal As SpotBotSignal) As SpotBotSignal

        Dim delaySeconds = Math.Max(0, _configuration.SimulationExecutionDelaySeconds)
        If delaySeconds <= 0 Then Return acceptedSignal
        If acceptedSignal IsNot Nothing AndAlso acceptedSignal.Direction = SpotBotSignalDirection.Sell Then
            _backtestPendingEntries.Remove(symbol)
            Return acceptedSignal
        End If

        Dim executionSignal As SpotBotSignal = Nothing
        Dim pending As PendingBacktestEntry = Nothing
        If _backtestPendingEntries.TryGetValue(symbol, pending) AndAlso
           pending IsNot Nothing AndAlso
           pending.DueAtUtc <= observedAt Then
            _backtestPendingEntries.Remove(symbol)
            Dim maximumGap = TimeSpan.FromSeconds(Math.Max(60L, CLng(delaySeconds) * 2L))
            If observedAt - pending.DueAtUtc <= maximumGap Then executionSignal = pending.Signal
            If executionSignal IsNot Nothing Then
                ' O preço de entrada é resolvido no ponto em que o atraso
                ' termina, em vez de reutilizar a cotação antiga do sinal.
                executionSignal.EntryPrice = 0D
            End If
        End If

        If acceptedSignal IsNot Nothing AndAlso
           acceptedSignal.Direction = SpotBotSignalDirection.Buy Then
            If executionSignal Is Nothing AndAlso Not _backtestPendingEntries.ContainsKey(symbol) Then
                _backtestPendingEntries(symbol) = New PendingBacktestEntry With {
                    .Signal = acceptedSignal,
                    .QueuedAtUtc = observedAt,
                    .DueAtUtc = observedAt.AddSeconds(delaySeconds)}
                _simulationLastAction = $"BACKTEST: entrada {symbol} aguardando {delaySeconds}s de latência"
            End If
        End If

        Return executionSignal
    End Function

    Private Function ApplySimulation(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        signal As SpotBotSignal,
        configuration As SpotBotConfiguration,
        completedTrades As List(Of SpotBotSimulationTrade),
        ByRef automaticExit As Boolean,
        ByRef stopAdjusted As Boolean,
        ByRef buyFilled As Boolean,
        gridClosedCandles As IReadOnlyList(Of SpotBotPricePoint),
        gridTrendCandles As IReadOnlyList(Of SpotBotPricePoint),
        Optional candleVolume As Decimal = 0D,
        Optional executionSnapshot As SpotBotExecutionSnapshot = Nothing) As SpotBotSimulationSnapshot

        SyncLock _sync
            automaticExit = False
            stopAdjusted = False
            _activeExecutionSnapshot = executionSnapshot
            _activeCandleVolume = Math.Max(0D, candleVolume)
            If completedTrades Is Nothing Then completedTrades = New List(Of SpotBotSimulationTrade)()
            Dim position As SimulationPosition = Nothing
            If _simulationPositions.TryGetValue(symbol, position) Then
                position.LastPrice = price
                If Not (_useRecordedGridStops AndAlso position.GridManaged) Then position.HighestPrice = Math.Max(position.HighestPrice, price)
            End If

            UpdateRiskBrakeStateLocked(timestampUtc, configuration)
            If _riskBrakeState = SpotBotRiskBrakeState.HardStop AndAlso
               configuration.RiskBrakeClosePositionsOnHardStop AndAlso
               _simulationPositions.Count > 0 Then
                CloseSimulationPositionsOnHardStopLocked(symbol, timestampUtc, configuration, completedTrades)
                automaticExit = True
                Return BuildSimulationSnapshotLocked(configuration)
            End If

            Dim pendingExit As PendingBacktestExit = Nothing
            If _useRecordedGridStops AndAlso _backtestPendingExits.TryGetValue(symbol, pendingExit) AndAlso
               pendingExit.GridLevelEntryPrice > 0D AndAlso pendingExit.Observation IsNot Nothing Then
                Return BuildSimulationSnapshotLocked(configuration)
            End If
            ProcessPendingBacktestExitsLocked(
                symbol,
                price,
                timestampUtc,
                configuration,
                completedTrades,
                gridClosedCandles)
            If completedTrades.Count > 0 Then
                automaticExit = True
                Return BuildSimulationSnapshotLocked(configuration)
            End If

            If position IsNot Nothing AndAlso position.EntryPrice > 0D Then
                If Not (_useRecordedGridStops AndAlso position.GridManaged) Then
                    stopAdjusted = UpdateDynamicStop(position, price, configuration, gridClosedCandles)
                End If
                Dim variationPercent = (price - position.EntryPrice) / position.EntryPrice * 100D
                Dim takeProfitPercent = Math.Max(0D, configuration.TakeProfitPercent)
                Dim stopLossPercent = Math.Max(0D, configuration.StopLossPercent)

                If Not position.GridManaged Then
                    Dim takeProfitReached = position.TakeProfitPrice > 0D AndAlso price >= position.TakeProfitPrice
                    If takeProfitReached OrElse
                       (position.TakeProfitPrice <= 0D AndAlso takeProfitPercent > 0D AndAlso variationPercent >= takeProfitPercent) Then
                        CloseSimulationPosition(symbol, price, timestampUtc, position, configuration, "TP", completedTrades, gridClosedCandles)
                        automaticExit = True
                        Return BuildSimulationSnapshotLocked(configuration)
                    End If

                    Dim stopLossReached = position.StopPrice > 0D AndAlso price <= position.StopPrice
                    If (stopLossReached OrElse
                        (position.StopPrice <= 0D AndAlso stopLossPercent > 0D AndAlso variationPercent <= -stopLossPercent)) Then
                        CloseSimulationPosition(symbol, price, timestampUtc, position, configuration, "SL", completedTrades, gridClosedCandles)
                        automaticExit = True
                        Return BuildSimulationSnapshotLocked(configuration)
                    End If
                Else
                    EnsureGridLevelsLocked(position, configuration)
                    If Not _useRecordedGridStops AndAlso CloseReachedGridStopsLocked(
                            symbol,
                            price,
                            timestampUtc,
                            position,
                            configuration,
                            gridClosedCandles,
                            completedTrades) > 0 Then
                        automaticExit = True
                        Return BuildSimulationSnapshotLocked(configuration)
                    End If

                    If CloseReachedGridLevelsLocked(
                            symbol,
                            price,
                            timestampUtc,
                            position,
                            configuration,
                            completedTrades,
                            gridClosedCandles) > 0 Then
                        automaticExit = True
                        Return BuildSimulationSnapshotLocked(configuration)
                    End If

                    Dim gridExitReason As String = Nothing
                    Dim maximumHoldingMinutes = Math.Max(0, configuration.GridV2MaximumHoldingMinutes)
                    Dim elapsed = If(position.EntryTimestampUtc = DateTime.MinValue,
                                     TimeSpan.Zero,
                                     timestampUtc - position.EntryTimestampUtc)
                    If maximumHoldingMinutes > 0 AndAlso
                       elapsed >= TimeSpan.FromMinutes(maximumHoldingMinutes) Then
                        gridExitReason = "TEMPO"
                    ElseIf maximumHoldingMinutes > 0 AndAlso
                           elapsed >= TimeSpan.FromMinutes(maximumHoldingMinutes * 0.75R) AndAlso
                           Not HasGridReductionBeenTaken(position, False) Then
                        gridExitReason = "TEMPO_REDUCE"
                    Else
                        Dim regimeDeteriorated = configuration.GridV2RegimeExitEnabled AndAlso
                                                 IsGridRegimeDeteriorated(gridTrendCandles, configuration)
                        If regimeDeteriorated Then
                            position.RegimeDeteriorationCount += 1
                        Else
                            position.RegimeDeteriorationCount = 0
                        End If
                        If regimeDeteriorated AndAlso position.RegimeDeteriorationCount >= 2 Then
                            gridExitReason = If(HasGridReductionBeenTaken(position, True), "REGIME", "REGIME_REDUCE")
                        End If
                    End If

                    If Not String.IsNullOrWhiteSpace(gridExitReason) Then
                        If gridExitReason.EndsWith("_REDUCE", StringComparison.OrdinalIgnoreCase) Then
                            If ReduceGridExposureLocked(symbol, price, timestampUtc, position, configuration, gridExitReason, completedTrades, gridClosedCandles) = 0 Then
                                CloseSimulationPosition(symbol, price, timestampUtc, position, configuration, gridExitReason.Replace("_REDUCE", String.Empty), completedTrades, gridClosedCandles)
                            End If
                        Else
                            CloseSimulationPosition(symbol, price, timestampUtc, position, configuration, gridExitReason, completedTrades, gridClosedCandles)
                        End If
                        automaticExit = True
                        Return BuildSimulationSnapshotLocked(configuration)
                    End If
                End If
            End If

            If signal IsNot Nothing AndAlso signal.SimulationOnly Then
                Select Case signal.Direction
                    Case SpotBotSignalDirection.Buy
                        Dim feeRate = GetSimulationFeeRate(configuration)
                        Dim marketEntryPrice = If(signal.EntryPrice > 0D, signal.EntryPrice, price)
                        Dim executionPrice = ApplySimulationEntrySlippage(marketEntryPrice, configuration, gridClosedCandles, _activeExecutionSnapshot)
                        Dim exitDrag = If(signal.GridBuyLevel > 0D, EstimateGridExitDrag(configuration, gridClosedCandles), 0D)
                        Dim rejection = GridEntryRejection(signal, executionPrice, feeRate, configuration, exitDrag)
                        If rejection IsNot Nothing Then
                            RecordGridDiagnosticLocked(symbol, timestampUtc, If(rejection.Contains("stop"), "Stop no fill", "Alvo líquido fora da faixa"))
                            _simulationLastAction = $"FILTRO Grid {symbol}: {rejection}"
                            Return BuildSimulationSnapshotLocked(configuration)
                        End If
                        If position Is Nothing Then
                            Dim isGridSignal = signal.GridManaged
                            Dim allocationPercent = Math.Min(100D, Math.Max(0D, configuration.SimulationAllocationPercent))
                            Dim requestedNotional As Decimal
                            If isGridSignal Then
                                requestedNotional = CalculateGridNotionalLocked(
                                    executionPrice,
                                    signal.StopPrice,
                                    configuration,
                                    Nothing)
                            Else
                                requestedNotional = _simulationQuoteBalance * allocationPercent / 100D
                                requestedNotional = Math.Min(requestedNotional, _simulationQuoteBalance / (1D + feeRate))
                            End If
                            Dim notional = LimitSimulationNotionalByExecution(
                                requestedNotional,
                                executionPrice,
                                configuration,
                                gridClosedCandles,
                                True)
                            Dim filledNotional = notional
                            If requestedNotional > 0D AndAlso
                               Not TryPrepareSimulationOrderLocked(
                                   symbol,
                                   timestampUtc,
                                   "BUY",
                                   requestedNotional,
                                   notional,
                                   configuration,
                                   filledNotional,
                                   executionPrice) Then
                                filledNotional = 0D
                            End If
                            notional = filledNotional

                            If notional > 0D AndAlso executionPrice > 0D Then
                                Dim fee = notional * feeRate
                                position = New SimulationPosition With {
                                    .Symbol = symbol,
                                    .Strategy = ResolveSignalStrategy(signal),
                                    .Quantity = notional / executionPrice,
                                    .EntryPrice = executionPrice,
                                    .CostBasis = notional + fee,
                                    .LastPrice = executionPrice,
                                     .HighestPrice = executionPrice,
                                    .StopPrice = signal.StopPrice,
                                    .TakeProfitPrice = signal.TakeProfitPrice,
                                     .SupportPrice = signal.SupportPrice,
                                     .InitialStopPrice = signal.StopPrice,
                                    .GridManaged = isGridSignal,
                                    .GridLevelCount = If(isGridSignal, 1, 0),
                                     .GridAnchorPrice = If(isGridSignal, executionPrice, 0D),
                                     .LastGridEntryPrice = If(isGridSignal, executionPrice, 0D),
                                     .GridSpacingPercent = If(isGridSignal,
                                                               Math.Max(0.01D, signal.GridSpacingPercent),
                                                               0D),
                                    .EntryTimestampUtc = timestampUtc
                                }
                                If isGridSignal Then
                                    position.GridLevels.Add(CreateGridLevel(
                                        executionPrice,
                                        notional / executionPrice,
                                        notional + fee,
                                        signal,
                                        configuration,
                                        position.EntryTimestampUtc))
                                    position.TakeProfitPrice = position.GridLevels(0).TakeProfitPrice
                                End If
                                _simulationPositions(symbol) = position
                                If signal.GridBuyLevel > 0D Then _gridEmergencyExits.Remove(symbol)
                                buyFilled = True
                                signal.Price = executionPrice
                                signal.TimestampUtc = timestampUtc
                                _simulationQuoteBalance -= notional + fee
                                _simulationLastAction = $"COMPRA simulada {symbol}: {position.Quantity:0.########} @ {price:0.########}"
                            End If
                        ElseIf signal.GridManaged AndAlso position.GridManaged AndAlso
                               position.GridLevelCount < Math.Max(1, configuration.GridV2MaxLevels) Then
                            Dim requestedNotional = CalculateGridNotionalLocked(
                                executionPrice,
                                signal.StopPrice,
                                configuration,
                                position)
                            Dim notional = LimitSimulationNotionalByExecution(
                                requestedNotional,
                                executionPrice,
                                configuration,
                                gridClosedCandles,
                                True)
                            Dim filledNotional = notional
                            If requestedNotional > 0D AndAlso
                               Not TryPrepareSimulationOrderLocked(
                                   symbol,
                                   timestampUtc,
                                   "BUY_GRID",
                                   requestedNotional,
                                   notional,
                                   configuration,
                                   filledNotional,
                                   executionPrice) Then
                                filledNotional = 0D
                            End If
                            notional = filledNotional
                            If notional > 0D AndAlso executionPrice > 0D Then
                                Dim fee = notional * feeRate
                                Dim addedQuantity = notional / executionPrice
                                Dim previousQuantity = position.Quantity
                                position.Quantity += addedQuantity
                                position.EntryPrice = If(position.Quantity <= 0D,
                                                         executionPrice,
                                                         ((previousQuantity * position.EntryPrice) + (addedQuantity * executionPrice)) / position.Quantity)
                                position.CostBasis += notional + fee
                                position.LastPrice = executionPrice
                                 position.HighestPrice = Math.Max(position.HighestPrice, executionPrice)
                                 If signal.SupportPrice > 0D Then
                                     position.SupportPrice = signal.SupportPrice
                                 End If
                                 If position.InitialStopPrice <= 0D AndAlso signal.StopPrice > 0D Then
                                     position.InitialStopPrice = signal.StopPrice
                                 End If
                                If signal.StopPrice > 0D Then
                                    position.StopPrice = If(position.StopPrice <= 0D, signal.StopPrice, Math.Min(position.StopPrice, signal.StopPrice))
                                End If
                                position.GridLevelCount += 1
                                 position.LastGridEntryPrice = executionPrice
                                 If position.GridAnchorPrice <= 0D Then position.GridAnchorPrice = executionPrice
                                 If signal.GridSpacingPercent > 0D Then
                                     position.GridSpacingPercent = signal.GridSpacingPercent
                                 End If
                                EnsureGridLevelsLocked(position, configuration)
                                position.GridLevels.Add(CreateGridLevel(
                                    executionPrice,
                                    addedQuantity,
                                    notional + fee,
                                    signal,
                                    configuration,
                                    timestampUtc))
                                RefreshGridAggregateLocked(position)
                                If signal.GridBuyLevel > 0D Then _gridEmergencyExits.Remove(symbol)
                                buyFilled = True
                                signal.Price = executionPrice
                                signal.TimestampUtc = timestampUtc
                                _simulationQuoteBalance -= notional + fee
                                _simulationLastAction = $"COMPRA grid nível {position.GridLevelCount} {symbol}: {addedQuantity:0.########} @ {price:0.########}"
                            End If
                        Else
                            _simulationLastAction = $"COMPRA ignorada {symbol}: posição já aberta"
                        End If

                    Case SpotBotSignalDirection.Sell
                        If position IsNot Nothing Then
                            If signal.GridManaged AndAlso position.GridManaged Then
                                EnsureGridLevelsLocked(position, configuration)
                                If CloseReachedGridLevelsLocked(
                                        symbol,
                                        price,
                                        timestampUtc,
                                        position,
                                        configuration,
                                        completedTrades,
                                        gridClosedCandles) = 0 Then
                                    _simulationLastAction = $"VENDA grid aguardando alvo individual {symbol}"
                                End If
                            Else
                                CloseSimulationPosition(symbol, price, timestampUtc, position, configuration, "VENDA", completedTrades, gridClosedCandles)
                            End If
                        Else
                            _simulationLastAction = $"VENDA ignorada {symbol}: sem posição aberta"
                        End If
                End Select
            End If

            Return BuildSimulationSnapshotLocked(configuration)
        End SyncLock
    End Function

    Private Shared Function IsGridStopConfirmed(
        currentPrice As Decimal,
        stopPrice As Decimal,
        configuration As SpotBotConfiguration,
        closedCandles As IReadOnlyList(Of SpotBotPricePoint),
        entryTimestampUtc As DateTime) As Boolean

        If currentPrice <= 0D OrElse stopPrice <= 0D Then Return False

        Dim emergencyBufferPercent = Math.Max(0D, configuration.GridV2StopEmergencyBufferPercent)
        If emergencyBufferPercent > 0D AndAlso
           currentPrice <= stopPrice * (1D - emergencyBufferPercent / 100D) Then
            Return True
        End If

        Dim requiredCandles = Math.Max(1, configuration.GridV2StopConfirmationCandles)
        If closedCandles Is Nothing OrElse closedCandles.Count < requiredCandles Then Return False

        For index = closedCandles.Count - requiredCandles To closedCandles.Count - 1
            Dim candle = closedCandles(index)
            If candle Is Nothing OrElse
               (entryTimestampUtc <> DateTime.MinValue AndAlso candle.TimestampUtc < entryTimestampUtc) OrElse
               candle.Close > stopPrice Then
                Return False
            End If
        Next

        Return True
    End Function

    Private Shared Function IsGridStopEmergencyTriggered(
        currentPrice As Decimal,
        stopPrice As Decimal,
        configuration As SpotBotConfiguration) As Boolean

        If currentPrice <= 0D OrElse stopPrice <= 0D OrElse configuration Is Nothing Then Return False
        Dim emergencyBufferPercent = Math.Max(0D, configuration.GridV2StopEmergencyBufferPercent)
        Return emergencyBufferPercent > 0D AndAlso
               currentPrice <= stopPrice * (1D - emergencyBufferPercent / 100D)
    End Function

    Private Function CalculateGridNotionalLocked(
        executionPrice As Decimal,
        stopPrice As Decimal,
        configuration As SpotBotConfiguration,
        position As SimulationPosition) As Decimal

        If configuration Is Nothing OrElse executionPrice <= 0D Then Return 0D

        Dim feeRate = GetSimulationFeeRate(configuration)
        Dim startingQuote = Math.Max(0D, configuration.SimulationStartingQuote)
        Dim levelAllocationPercent = Math.Min(100D, Math.Max(0D, configuration.GridV2LevelAllocationPercent))
        Dim maxExposurePercent = Math.Min(100D, Math.Max(0D, configuration.GridV2MaxExposurePercent))
        Dim reservePercent = Math.Min(95D, Math.Max(0D, configuration.GridV2ReserveQuotePercent))
        Dim riskPercent = Math.Min(100D, Math.Max(0D, configuration.GridV2RiskPerTradePercent))

        Dim levelIndex = If(position Is Nothing, 1, Math.Max(1, position.GridLevelCount + 1))
        Dim exposureMultiplier = 1D
        If configuration.GridV2ProgressiveExposureEnabled Then
            Dim reductionPercent = Math.Min(100D, Math.Max(0D, configuration.GridV2ProgressiveExposureReductionPercent))
            exposureMultiplier = Math.Pow(1D - (CDbl(reductionPercent) / 100D), Math.Max(0, levelIndex - 1))
        End If
        Dim levelLimit = startingQuote * levelAllocationPercent / 100D * CDec(Math.Max(0D, exposureMultiplier))
        Dim maxExposure = startingQuote * maxExposurePercent / 100D
        Dim currentExposure = If(position Is Nothing, 0D, Math.Max(0D, position.CostBasis))
        Dim remainingExposure = Math.Max(0D, maxExposure - currentExposure)
        Dim reservedQuote = startingQuote * reservePercent / 100D
        Dim spendableQuote = Math.Max(0D, _simulationQuoteBalance - reservedQuote)
        Dim cashLimit = If(feeRate <= 0D, spendableQuote, spendableQuote / (1D + feeRate))

        Dim riskLimit = Decimal.MaxValue
        If stopPrice > 0D AndAlso stopPrice < executionPrice AndAlso riskPercent > 0D Then
            Dim riskBudget = startingQuote * riskPercent / 100D
            Dim stopDistance = executionPrice - stopPrice
            If stopDistance > 0D Then
                riskLimit = riskBudget * executionPrice / stopDistance
            End If
        ElseIf stopPrice > 0D AndAlso stopPrice >= executionPrice Then
            Return 0D
        End If

        Return Math.Max(0D, Math.Min(levelLimit,
            Math.Min(riskLimit, Math.Min(cashLimit, remainingExposure))))
    End Function

    Private Shared Function LimitSimulationNotionalByVolume(
        requestedNotional As Decimal,
        executionPrice As Decimal,
        configuration As SpotBotConfiguration,
        closedCandles As IReadOnlyList(Of SpotBotPricePoint),
        currentCandleVolume As Decimal) As Decimal

        If requestedNotional <= 0D OrElse executionPrice <= 0D OrElse configuration Is Nothing Then Return 0D
        Dim participationPercent = Math.Min(100D, Math.Max(0D, configuration.SimulationVolumeParticipationPercent))
        If participationPercent >= 100D Then Return requestedNotional

        Dim baseVolume = Math.Max(0D, currentCandleVolume)
        If baseVolume <= 0D AndAlso closedCandles IsNot Nothing AndAlso closedCandles.Count > 0 Then
            baseVolume = Math.Max(0D, closedCandles(closedCandles.Count - 1).Volume)
        End If

        ' Sem volume base não há como estimar capacidade de preenchimento; a
        ' simulação conserva a ordem em vez de inventar um limite.
        If baseVolume <= 0D Then Return requestedNotional

        Dim quoteCapacity = baseVolume * executionPrice * participationPercent / 100D
        Return Math.Max(0D, Math.Min(requestedNotional, quoteCapacity))
    End Function

    Private Function TryPrepareSimulationOrderLocked(
        symbol As String,
        timestampUtc As DateTime,
        side As String,
        requestedNotional As Decimal,
        liquidityLimitedNotional As Decimal,
        configuration As SpotBotConfiguration,
        ByRef filledNotional As Decimal,
        Optional executionPrice As Decimal = 0D) As Boolean

        filledNotional = Math.Max(0D, Math.Min(requestedNotional, liquidityLimitedNotional))
        If requestedNotional <= 0D OrElse configuration Is Nothing Then Return False

        _simulationRequestedOrders += 1
        Dim rejectionPercent = Math.Min(100D, Math.Max(0D, configuration.SimulationOrderRejectionPercent))
        If rejectionPercent > 0D AndAlso
           GetBacktestExecutionRoll(symbol, timestampUtc, side, 11) < rejectionPercent Then
            _simulationRejectedOrders += 1
            filledNotional = 0D
            _simulationLastAction = $"ORDEM rejeitada simulada {symbol} ({side})"
            Return False
        End If

        If filledNotional <= 0D Then
            _simulationLastAction = $"ORDEM sem liquidez simulada {symbol} ({side})"
            Return False
        End If

        Dim partialProbability = If(configuration.SimulationPartialFillEnabled,
                                    Math.Min(100D, Math.Max(0D, configuration.SimulationPartialFillProbabilityPercent)),
                                    0D)
        If partialProbability > 0D AndAlso
           GetBacktestExecutionRoll(symbol, timestampUtc, side, 23) < partialProbability Then
            Dim minimumFill = Math.Min(100D, Math.Max(1D, configuration.SimulationMinimumFillPercent))
            Dim fillRange = Math.Max(0D, 100D - minimumFill)
            Dim fillPercent = minimumFill + fillRange * GetBacktestExecutionRoll(symbol, timestampUtc, side, 37) / 100D
            filledNotional *= fillPercent / 100D
        End If

        If filledNotional < requestedNotional * (1D - 0.0000001D) Then
            _simulationPartialFills += 1
        End If
        If executionPrice > 0D Then
            Dim snapshot = _activeExecutionSnapshot
            Dim quantityStep = If(snapshot Is Nothing, 0D, snapshot.QuantityStep)
            If quantityStep <= 0D Then quantityStep = configuration.SimulationQuantityStep
            Dim quantity = filledNotional / executionPrice
            If quantityStep > 0D Then
                quantity = Math.Floor(quantity / quantityStep) * quantityStep
            End If
            filledNotional = Math.Max(0D, quantity * executionPrice)

            Dim minimumNotional = If(snapshot Is Nothing, 0D, snapshot.MinimumNotional)
            If minimumNotional <= 0D Then minimumNotional = configuration.SimulationMinimumNotional
            If minimumNotional > 0D AndAlso filledNotional < minimumNotional Then
                filledNotional = 0D
                _simulationLastAction = $"ORDEM abaixo do minNotional simulada {symbol} ({side})"
                Return False
            End If
        End If
        If filledNotional > 0D Then
            _simulationFilledOrders += 1
            Return True
        End If
        Return False
    End Function

    Private Shared Function GetBacktestExecutionRoll(
        symbol As String,
        timestampUtc As DateTime,
        side As String,
        salt As Integer) As Decimal

        Dim hash As Long = 17L
        Dim seedText = (If(symbol, String.Empty).ToUpperInvariant() & "|" & If(side, String.Empty).ToUpperInvariant())
        For Each character In seedText
            hash = (hash * 31L + AscW(character)) Mod 2147483629L
        Next
        hash = (hash * 31L + (timestampUtc.Ticks Mod 2147483629L)) Mod 2147483629L
        hash = (hash * 31L + salt) Mod 2147483629L
        If hash < 0L Then hash = -hash
        Return CDec(hash Mod 1000000L) / 10000D
    End Function

    Private Shared Function CalculateSimulationSlippagePercent(
        configuration As SpotBotConfiguration,
        closedCandles As IReadOnlyList(Of SpotBotPricePoint)) As Decimal

        Dim baseSlippage = Math.Min(5D, Math.Max(0D, If(configuration Is Nothing, 0D, configuration.SimulationSlippagePercent)))
        If configuration Is Nothing OrElse Not configuration.SimulationDynamicSlippageEnabled Then
            Return Math.Min(
                Math.Max(0D, If(configuration Is Nothing, 5D, configuration.SimulationMaximumSlippagePercent)),
                baseSlippage)
        End If
        If closedCandles Is Nothing OrElse closedCandles.Count < 3 Then
            Dim limitedBase = Math.Min(10D, Math.Max(baseSlippage, configuration.SimulationMaximumSlippagePercent))
            Return Math.Min(limitedBase, baseSlippage)
        End If

        Dim rangeSum As Decimal = 0D
        Dim validRanges As Integer = 0
        For Each candle In closedCandles
            If candle Is Nothing OrElse candle.Close <= 0D Then Continue For
            rangeSum += Math.Max(0D, candle.High - candle.Low) / candle.Close * 100D
            validRanges += 1
        Next
        If validRanges = 0 Then Return baseSlippage

        ' Usa metade do range médio como proxy simples de impacto. O limite
        ' evita que uma vela anormal transforme a simulação em um bloqueio.
        Dim volatilitySlippage = (rangeSum / validRanges) * 0.5D *
                                 Math.Min(10D, Math.Max(0D, configuration.SimulationDynamicSlippageMultiplier))
        Dim maximumSlippage = Math.Min(10D, Math.Max(baseSlippage, configuration.SimulationMaximumSlippagePercent))
        Return Math.Min(maximumSlippage, Math.Max(baseSlippage, volatilitySlippage))
    End Function

    Private Shared Function ApplySimulationEntrySlippage(
        price As Decimal,
        configuration As SpotBotConfiguration,
        Optional closedCandles As IReadOnlyList(Of SpotBotPricePoint) = Nothing,
        Optional executionSnapshot As SpotBotExecutionSnapshot = Nothing) As Decimal
        If price <= 0D Then Return 0D
        Dim useBook = configuration Is Nothing OrElse configuration.SimulationUseExecutionBook
        Dim bookPrice = If(executionSnapshot Is Nothing, 0D, executionSnapshot.AskPrice)
        Dim referencePrice = If(useBook AndAlso bookPrice > 0D, bookPrice, price)
        Dim slippage = CalculateSimulationSlippagePercent(configuration, closedCandles)
        Dim spreadHalf = If(useBook AndAlso bookPrice > 0D, 0D,
                            Math.Max(0D, If(configuration Is Nothing, 0D, configuration.SimulationSpreadPercent)) / 2D)
        Dim executionPrice = referencePrice * (1D + (slippage + spreadHalf) / 100D)
        Return RoundSimulationPrice(executionPrice, configuration, executionSnapshot, True)
    End Function

    Private Shared Function ApplySimulationExitSlippage(
        price As Decimal,
        configuration As SpotBotConfiguration,
        Optional closedCandles As IReadOnlyList(Of SpotBotPricePoint) = Nothing,
        Optional executionSnapshot As SpotBotExecutionSnapshot = Nothing) As Decimal
        If price <= 0D Then Return 0D
        Dim useBook = configuration Is Nothing OrElse configuration.SimulationUseExecutionBook
        Dim bookPrice = If(executionSnapshot Is Nothing, 0D, executionSnapshot.BidPrice)
        Dim referencePrice = If(useBook AndAlso bookPrice > 0D, bookPrice, price)
        Dim slippage = CalculateSimulationSlippagePercent(configuration, closedCandles)
        Dim spreadHalf = If(useBook AndAlso bookPrice > 0D, 0D,
                            Math.Max(0D, If(configuration Is Nothing, 0D, configuration.SimulationSpreadPercent)) / 2D)
        Dim executionPrice = referencePrice * Math.Max(0D, 1D - (slippage + spreadHalf) / 100D)
        Return RoundSimulationPrice(executionPrice, configuration, executionSnapshot, False)
    End Function

    Private Shared Function RoundSimulationPrice(
        price As Decimal,
        configuration As SpotBotConfiguration,
        executionSnapshot As SpotBotExecutionSnapshot,
        isBuy As Boolean) As Decimal
        If price <= 0D Then Return 0D
        Dim tick = If(executionSnapshot Is Nothing, 0D, executionSnapshot.PriceTickSize)
        If tick <= 0D AndAlso configuration IsNot Nothing Then tick = configuration.SimulationPriceTickSize
        If tick <= 0D Then Return price
        Dim steps = price / tick
        Dim rounded = If(isBuy, Math.Ceiling(steps), Math.Floor(steps)) * tick
        Return Math.Max(tick, rounded)
    End Function

    Private Function GetSimulationFeeRate(configuration As SpotBotConfiguration) As Decimal
        If configuration Is Nothing Then Return 0D
        Dim snapshot = _activeExecutionSnapshot
        Dim feeRate = If(configuration.SimulationUseTakerFee,
                         configuration.SimulationTakerFeeRate,
                         configuration.SimulationMakerFeeRate)
        If snapshot IsNot Nothing Then
            Dim bookFee = If(configuration.SimulationUseTakerFee,
                             snapshot.TakerFeeRate,
                             snapshot.MakerFeeRate)
            If bookFee > 0D Then feeRate = bookFee
        End If
        If feeRate <= 0D Then feeRate = configuration.SimulationFeeRate
        Return Math.Max(0D, feeRate)
    End Function

    Private Function LimitSimulationNotionalByExecution(
        requestedNotional As Decimal,
        executionPrice As Decimal,
        configuration As SpotBotConfiguration,
        closedCandles As IReadOnlyList(Of SpotBotPricePoint),
        isBuy As Boolean) As Decimal

        Dim limited = LimitSimulationNotionalByVolume(
            requestedNotional,
            executionPrice,
            configuration,
            closedCandles,
            _activeCandleVolume)
        If limited <= 0D Then Return 0D

        Dim snapshot = _activeExecutionSnapshot
        If snapshot Is Nothing OrElse configuration Is Nothing OrElse
           Not configuration.SimulationUseExecutionBook Then
            Return limited
        End If

        Dim depth = If(isBuy, snapshot.AskDepthQuote, snapshot.BidDepthQuote)
        If depth > 0D Then
            limited = Math.Min(limited, depth)
        End If
        Return Math.Max(0D, limited)
    End Function

    Private Function AreExistingPositionsProfitableForNewPositionLocked(
        candidateSymbol As String,
        configuration As SpotBotConfiguration,
        closedCandles As IReadOnlyList(Of SpotBotPricePoint),
        ByRef reason As String) As Boolean

        reason = String.Empty
        If configuration Is Nothing OrElse Not configuration.NewPositionProfitGateEnabled Then Return True

        Dim minimumNetRoi = Math.Max(0D, configuration.MinimumNetProfitBeforeNewPositionPercent)
        For Each position In _simulationPositions.Values
            If position Is Nothing OrElse position.Quantity <= 0D Then Continue For
            If String.Equals(position.Symbol, candidateSymbol, StringComparison.OrdinalIgnoreCase) Then Continue For

            Dim netRoiPercent As Decimal
            If Not TryCalculateNetPositionRoiPercent(position, configuration, closedCandles, netRoiPercent) Then
                reason = $"{position.Symbol} sem preço líquido disponível"
                Return False
            End If

            If netRoiPercent < minimumNetRoi Then
                ' Mantém a mensagem estável para não poluir o log a cada tick;
                ' o valor calculado completo permanece no Debug para diagnóstico.
                reason = $"{position.Symbol} abaixo de +{minimumNetRoi:0.##}% líquido"
                Debug.WriteLine(
                    $"[FILTRO LUCRO] {position.Symbol}: ROI líquido estimado {netRoiPercent:0.##}% " &
                    $"(mínimo +{minimumNetRoi:0.##}%).")
                Return False
            End If
        Next

        Return True
    End Function

    Private Function TryCalculateNetPositionRoiPercent(
        position As SimulationPosition,
        configuration As SpotBotConfiguration,
        closedCandles As IReadOnlyList(Of SpotBotPricePoint),
        ByRef netRoiPercent As Decimal) As Boolean

        netRoiPercent = Decimal.MinValue
        If position Is Nothing OrElse configuration Is Nothing OrElse
           position.Quantity <= 0D OrElse position.CostBasis <= 0D OrElse
           position.LastPrice <= 0D Then
            Return False
        End If

        ' CostBasis já contém o custo da entrada e sua taxa. Aqui estimamos a
        ' saída adversa, descontamos a taxa da saída e comparamos o líquido ao
        ' capital efetivamente comprometido.
        Dim estimatedExitPrice = ApplySimulationExitSlippage(position.LastPrice, configuration, closedCandles, _activeExecutionSnapshot)
        If estimatedExitPrice <= 0D Then Return False

        Dim grossExit = position.Quantity * estimatedExitPrice
        Dim exitFee = grossExit * GetSimulationFeeRate(configuration)
        Dim netExit = grossExit - exitFee
        Dim netPnl = netExit - position.CostBasis
        netRoiPercent = netPnl / position.CostBasis * 100D
        Return True
    End Function

    Friend Shared Function HasEmergencyRecovery(candle As SpotBotPricePoint, emergencyUtc As DateTime,
                                                 nowUtc As DateTime, buyLevel As Decimal, price As Decimal) As Boolean
        Return candle IsNot Nothing AndAlso candle.TimestampUtc >= emergencyUtc AndAlso
               candle.TimestampUtc.AddMinutes(5) <= nowUtc AndAlso candle.IsBullish AndAlso
               candle.Low <= buyLevel AndAlso candle.Close > buyLevel AndAlso price > candle.High
    End Function

    Friend Shared Function EstimateGridExitDrag(configuration As SpotBotConfiguration,
                                                 candles As IReadOnlyList(Of SpotBotPricePoint)) As Decimal
        Return Math.Min(0.99D, (CalculateSimulationSlippagePercent(configuration, candles) +
                               Math.Max(0D, configuration.SimulationSpreadPercent) / 2D) / 100D)
    End Function

    Friend Shared Function MinimumNetGridTarget(entry As Decimal, stopPrice As Decimal, fee As Decimal, exitDrag As Decimal) As Decimal
        Dim netExitFactor = (1D - fee) * (1D - exitDrag)
        If netExitFactor <= 0D Then Return Decimal.MaxValue
        Return 2D * entry * (1D + fee) / netExitFactor - stopPrice
    End Function

    Friend Shared Function GridEntryRejection(signal As SpotBotSignal, fill As Decimal, fee As Decimal,
                                              configuration As SpotBotConfiguration, Optional exitDrag As Decimal = 0D) As String
        If signal.GridBuyLevel <= 0D Then Return Nothing
        If fill <= 0D OrElse signal.StopPrice <= 0D OrElse signal.StopPrice >= fill Then Return "stop inválido no fill"
        Dim distance = (fill - signal.StopPrice) / fill * 100D
        If distance > configuration.GridV2MaximumStopPercent Then Return $"distância ao stop {distance:0.###}% acima do limite"

        Dim minimumTarget = MinimumNetGridTarget(fill, signal.StopPrice, fee, exitDrag)
        Dim target = Math.Max(signal.TakeProfitPrice, minimumTarget)
        If signal.GridTargetCeiling > 0D Then
            If target > signal.GridTargetCeiling Then
                Return $"alvo acima da faixa do Grid (necessário {target:G8}, máximo {signal.GridTargetCeiling:G8})"
            End If
            signal.TakeProfitPrice = target
        ElseIf minimumTarget > signal.TakeProfitPrice Then
            Return "alvo planejado oferece menos de 1R líquido após taxas"
        End If
        Return Nothing
    End Function

    Private Sub RecordGridDiagnosticLocked(symbol As String, timestampUtc As DateTime, reason As String)
        Dim minute = timestampUtc.Ticks \ TimeSpan.TicksPerMinute
        Dim key = (symbol, reason)
        Dim previousMinute As Long
        If _gridDiagnosticMinute.TryGetValue(key, previousMinute) AndAlso previousMinute >= minute Then Return
        _gridDiagnosticMinute(key) = minute
        Dim count As Long
        _gridEntryDiagnostics.TryGetValue(reason, count)
        _gridEntryDiagnostics(reason) = count + 1
    End Sub

    Private Shared Function CreateGridLevel(
        entryPrice As Decimal,
        quantity As Decimal,
        costBasis As Decimal,
        signal As SpotBotSignal,
        configuration As SpotBotConfiguration,
        openedAtUtc As DateTime) As SpotBotGridLevel

        Dim spacingPercent = Math.Max(
            0.01D,
            If(signal Is Nothing OrElse signal.GridSpacingPercent <= 0D,
               configuration.GridV2SpacingMinimumPercent,
               signal.GridSpacingPercent))
        ' O alvo individual não pode ficar menor que o risco estrutural do
        ' nível. Mantemos a grade responsiva, mas exigimos no mínimo 1,5R para
        ' que um stop não exija vários pequenos ganhos para ser compensado.
        Dim stopDistancePercent = If(
            signal Is Nothing OrElse entryPrice <= 0D OrElse signal.StopPrice <= 0D,
            0D,
            Math.Max(0D, (entryPrice - signal.StopPrice) / entryPrice * 100D))
        Dim minimumTargetPercent = Math.Max(spacingPercent, stopDistancePercent * 1.5D)
        Dim targetPrice = entryPrice * (1D + minimumTargetPercent / 100D)
        If signal IsNot Nothing AndAlso signal.TakeProfitPrice > entryPrice Then
            targetPrice = If(signal.GridBuyLevel > 0D, signal.TakeProfitPrice, Math.Max(targetPrice, signal.TakeProfitPrice))
        End If
        Return New SpotBotGridLevel With {
            .EntryPrice = entryPrice,
            .Quantity = Math.Max(0D, quantity),
            .CostBasis = Math.Max(0D, costBasis),
            .TakeProfitPrice = Math.Max(0D, targetPrice),
            .StopPrice = If(signal Is Nothing, 0D, Math.Max(0D, signal.StopPrice)),
            .OpenedAtUtc = If(openedAtUtc = DateTime.MinValue, DateTime.UtcNow, openedAtUtc)
        }
    End Function

    Private Sub EnsureGridLevelsLocked(position As SimulationPosition, configuration As SpotBotConfiguration)
        If position Is Nothing OrElse Not position.GridManaged OrElse position.Quantity <= 0D Then Return
        If position.GridLevels Is Nothing Then position.GridLevels = New List(Of SpotBotGridLevel)()
        If position.GridLevels.Count > 0 Then Return

        Dim syntheticSignal As New SpotBotSignal With {
            .GridSpacingPercent = If(position.GridSpacingPercent > 0D,
                                      position.GridSpacingPercent,
                                      configuration.GridV2SpacingMinimumPercent),
            .TakeProfitPrice = position.TakeProfitPrice,
            .StopPrice = position.StopPrice
        }
        position.GridLevels.Add(CreateGridLevel(
            position.EntryPrice,
            position.Quantity,
            position.CostBasis,
            syntheticSignal,
            configuration,
            position.EntryTimestampUtc))
        RefreshGridAggregateLocked(position)
    End Sub

    Private Shared Sub RefreshGridAggregateLocked(position As SimulationPosition)
        If position Is Nothing OrElse position.GridLevels Is Nothing OrElse position.GridLevels.Count = 0 Then
            If position IsNot Nothing Then position.GridLevelCount = 0
            Return
        End If

        Dim totalQuantity = position.GridLevels.Sum(Function(level) Math.Max(0D, level.Quantity))
        Dim totalCost = position.GridLevels.Sum(Function(level) Math.Max(0D, level.CostBasis))
        If totalQuantity <= 0D Then
            position.GridLevels.Clear()
            position.GridLevelCount = 0
            Return
        End If

        position.Quantity = totalQuantity
        position.CostBasis = totalCost
        position.EntryPrice = position.GridLevels.Sum(Function(level) level.EntryPrice * Math.Max(0D, level.Quantity)) / totalQuantity
        position.GridLevelCount = position.GridLevels.Count
        position.TakeProfitPrice = position.GridLevels.
            Where(Function(level) level.TakeProfitPrice > 0D).
            Select(Function(level) level.TakeProfitPrice).
            DefaultIfEmpty(0D).
            Min()
        position.StopPrice = position.GridLevels.
            Where(Function(level) level.StopPrice > 0D).
            Select(Function(level) level.StopPrice).
            DefaultIfEmpty(0D).
            Min()
        Dim lastLevel = position.GridLevels.OrderByDescending(Function(level) level.OpenedAtUtc).First()
        position.LastGridEntryPrice = lastLevel.EntryPrice
        position.EntryTimestampUtc = position.GridLevels.Min(Function(level) level.OpenedAtUtc)
    End Sub

    Private Function CloseReachedGridLevelsLocked(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        position As SimulationPosition,
        configuration As SpotBotConfiguration,
        completedTrades As List(Of SpotBotSimulationTrade),
        Optional closedCandles As IReadOnlyList(Of SpotBotPricePoint) = Nothing) As Integer

        If position Is Nothing OrElse position.GridLevels Is Nothing OrElse price <= 0D Then Return 0
        Dim reached = position.GridLevels.
            Where(Function(level) level IsNot Nothing AndAlso level.Quantity > 0D AndAlso
                                level.TakeProfitPrice > 0D AndAlso price >= level.TakeProfitPrice).
            OrderBy(Function(level) level.TakeProfitPrice).
            ToList()
        Dim closedCount = 0
        For Each level In reached
            If position.GridLevels.Contains(level) Then
                Dim quantityToClose = level.Quantity
                If Not level.PartialTargetTaken Then
                    Dim partialPercent = Math.Min(100D, Math.Max(1D, configuration.GridV2PartialExitPercent))
                    quantityToClose = level.Quantity * partialPercent / 100D
                    If partialPercent >= 100D Then quantityToClose = level.Quantity
                End If
                If quantityToClose > 0D AndAlso CloseGridLevelQuantityLocked(
                        symbol,
                        price,
                        timestampUtc,
                        position,
                        level,
                        quantityToClose,
                        configuration,
                        "TP_NIVEL",
                        completedTrades,
                        closedCandles) Then
                    closedCount += 1
                End If
            End If
        Next
        Return closedCount
    End Function

    Private Function CloseReachedGridStopsLocked(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        position As SimulationPosition,
        configuration As SpotBotConfiguration,
        closedCandles As IReadOnlyList(Of SpotBotPricePoint),
        completedTrades As List(Of SpotBotSimulationTrade)) As Integer

        If position Is Nothing OrElse position.GridLevels Is Nothing OrElse price <= 0D Then Return 0
        Dim reached = position.GridLevels.
            Where(Function(level) level IsNot Nothing AndAlso level.Quantity > 0D AndAlso level.StopPrice > 0D AndAlso
                                price <= level.StopPrice).
            OrderBy(Function(level) level.StopPrice).
            ToList()
        Dim closedCount = 0
        For Each level In reached
            If Not position.GridLevels.Contains(level) Then Continue For
            Dim emergency = IsGridStopEmergencyTriggered(price, level.StopPrice, configuration)
            Dim confirmed = Not configuration.GridV2StopConfirmationEnabled OrElse
                            IsGridStopConfirmed(price, level.StopPrice, configuration, closedCandles, level.OpenedAtUtc)
            If emergency OrElse confirmed Then
                Dim reason = If(emergency, "SL_EMERGENCY", "SL_CONFIRMED")
                If CloseGridLevelQuantityLocked(
                    symbol,
                    price,
                    timestampUtc,
                    position,
                    level,
                    level.Quantity,
                    configuration,
                    reason,
                    completedTrades,
                    closedCandles) Then
                    closedCount += 1
                End If
            End If
        Next
        Return closedCount
    End Function

    Private Function ReduceGridExposureLocked(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        position As SimulationPosition,
        configuration As SpotBotConfiguration,
        exitReason As String,
        completedTrades As List(Of SpotBotSimulationTrade),
        Optional closedCandles As IReadOnlyList(Of SpotBotPricePoint) = Nothing) As Integer

        If position Is Nothing OrElse position.GridLevels Is Nothing OrElse position.Quantity <= 0D Then Return 0
        Dim reductionPercent = If(exitReason.Equals("REGIME_REDUCE", StringComparison.OrdinalIgnoreCase),
                                  configuration.GridV2RegimeReductionPercent,
                                  configuration.GridV2TimeReductionPercent)
        reductionPercent = Math.Min(100D, Math.Max(1D, reductionPercent))
        Dim remainingToClose = position.Quantity * reductionPercent / 100D
        Dim closedCount = 0
        For Each level In position.GridLevels.OrderByDescending(Function(item) item.OpenedAtUtc).ToList()
            If remainingToClose <= 0D OrElse Not position.GridLevels.Contains(level) Then Exit For
            Dim quantityToClose = Math.Min(level.Quantity, remainingToClose)
            If quantityToClose <= 0D Then Continue For
            Dim beforeQuantity = level.Quantity
            Dim filled = CloseGridLevelQuantityLocked(
                symbol,
                price,
                timestampUtc,
                position,
                level,
                quantityToClose,
                configuration,
                exitReason,
                completedTrades,
                closedCandles)
            If filled Then
                remainingToClose -= Math.Max(0D, beforeQuantity - level.Quantity)
                closedCount += 1
            End If
        Next

        If position.GridLevels IsNot Nothing Then
            For Each level In position.GridLevels
                If exitReason.Equals("REGIME_REDUCE", StringComparison.OrdinalIgnoreCase) Then
                    level.RegimeReductionTaken = True
                Else
                    level.TimeReductionTaken = True
                End If
            Next
        End If
        Return closedCount
    End Function

    Private Shared Function HasGridReductionBeenTaken(
        position As SimulationPosition,
        regimeReduction As Boolean) As Boolean

        If position Is Nothing OrElse position.GridLevels Is Nothing OrElse position.GridLevels.Count = 0 Then Return False
        If regimeReduction Then
            Return position.GridLevels.All(Function(level) level.RegimeReductionTaken)
        End If
        Return position.GridLevels.All(Function(level) level.TimeReductionTaken)
    End Function

    Private Sub CloseGridLevelLocked(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        position As SimulationPosition,
        level As SpotBotGridLevel,
        configuration As SpotBotConfiguration,
        completedTrades As List(Of SpotBotSimulationTrade))

        If level Is Nothing Then Return
        CloseGridLevelQuantityLocked(symbol, price, timestampUtc, position, level, level.Quantity, configuration, "TP_NIVEL", completedTrades)
    End Sub

    Private Function CloseGridLevelQuantityLocked(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        position As SimulationPosition,
        level As SpotBotGridLevel,
        quantityToClose As Decimal,
        configuration As SpotBotConfiguration,
        exitReason As String,
        completedTrades As List(Of SpotBotSimulationTrade),
        Optional closedCandles As IReadOnlyList(Of SpotBotPricePoint) = Nothing,
        Optional bypassLatency As Boolean = False,
        Optional observation As SpotBotStopObservation = Nothing) As Boolean

        If position Is Nothing OrElse level Is Nothing OrElse level.Quantity <= 0D Then Return False
        quantityToClose = Math.Min(level.Quantity, Math.Max(0D, quantityToClose))
        If quantityToClose <= 0D Then Return False
        If observation Is Nothing AndAlso exitReason.StartsWith("SL", StringComparison.OrdinalIgnoreCase) Then
            observation = ObserveStop(timestampUtc, price, _activeExecutionSnapshot)
        End If
        If Not bypassLatency AndAlso QueuePendingBacktestExitLocked(
                symbol,
                timestampUtc,
                exitReason,
                quantityToClose,
                level.EntryPrice,
                configuration, observation) Then
            Return False
        End If
        Dim exitPrice = ApplySimulationExitSlippage(price, configuration, closedCandles, _activeExecutionSnapshot)
        If exitPrice <= 0D Then Return False
        Dim requestedNotional = quantityToClose * exitPrice
        Dim liquidityNotional = LimitSimulationNotionalByExecution(
            requestedNotional,
            exitPrice,
            configuration,
            closedCandles,
            False)
        Dim filledNotional = liquidityNotional
        If Not TryPrepareSimulationOrderLocked(
                symbol,
                timestampUtc,
                "SELL_GRID",
                requestedNotional,
                liquidityNotional,
                configuration,
                filledNotional,
                exitPrice) Then
            Return False
        End If
        quantityToClose = Math.Min(quantityToClose, filledNotional / exitPrice)
        If quantityToClose <= 0D Then Return False
        Dim proportion = If(level.Quantity <= 0D, 1D, quantityToClose / level.Quantity)
        Dim costBasis = level.CostBasis * proportion
        Dim feeRate = GetSimulationFeeRate(configuration)
        Dim gross = quantityToClose * exitPrice
        Dim fee = gross * feeRate
        Dim net = gross - fee
        Dim tradePnl = net - costBasis
        Dim completedTrade = New SpotBotSimulationTrade With {
            .Symbol = symbol,
            .Strategy = If(position.Strategy, "Grid V2"),
            .ExitReason = If(exitReason, "TP_NIVEL"),
            .Quantity = quantityToClose,
            .EntryPrice = level.EntryPrice,
            .ExitPrice = exitPrice,
            .CostBasis = costBasis,
            .GrossProceeds = gross,
            .Fees = fee,
            .Pnl = tradePnl,
            .SupportPrice = position.SupportPrice,
            .InitialStopPrice = position.InitialStopPrice,
            .ExitStopPrice = level.StopPrice,
            .OpenedAtUtc = level.OpenedAtUtc,
            .ClosedAtUtc = timestampUtc
        }

        _simulationQuoteBalance += net
        _simulationRealizedPnl += tradePnl
        _simulationCompletedTrades += 1
        If tradePnl > 0D Then
            _simulationWinningTrades += 1
        ElseIf tradePnl < 0D Then
            _simulationLosingTrades += 1
        End If
        level.Quantity -= quantityToClose
        level.CostBasis = Math.Max(0D, level.CostBasis - costBasis)
        Dim protectedRemainder = level.Quantity > 0.0000000001D AndAlso
                                 Not level.PartialTargetTaken AndAlso
                                 String.Equals(exitReason, "TP_NIVEL", StringComparison.OrdinalIgnoreCase)
        If protectedRemainder Then
            level.PartialTargetTaken = True
            level.TakeProfitPrice = 0D
            Dim breakEvenOffset = Math.Max(0D, configuration.BreakEvenOffsetPercent)
            Dim protectedStop = level.EntryPrice * (1D + breakEvenOffset / 100D)
            level.StopPrice = Math.Max(level.StopPrice, protectedStop)
        End If
        If level.Quantity <= 0.0000000001D Then
            position.GridLevels.Remove(level)
        End If
        RefreshGridAggregateLocked(position)
        If position.GridLevels Is Nothing OrElse position.GridLevels.Count = 0 Then
            _simulationPositions.Remove(symbol)
            _lastExits(symbol) = timestampUtc
        End If
        Dim actionText = If(exitReason.Equals("TP_NIVEL", StringComparison.OrdinalIgnoreCase),
                            "TP nível",
                            If(exitReason.Equals("SL_EMERGENCY", StringComparison.OrdinalIgnoreCase),
                               "SL emergência",
                               If(exitReason.Equals("SL_CONFIRMED", StringComparison.OrdinalIgnoreCase),
                                  "SL confirmado",
                                  If(exitReason.Equals("REGIME_REDUCE", StringComparison.OrdinalIgnoreCase),
                                     "REGIME redução",
                                     If(exitReason.Equals("TEMPO_REDUCE", StringComparison.OrdinalIgnoreCase), "TEMPO redução", exitReason)))))
        CaptureTradeExitBook(completedTrade, price, timestampUtc, _activeExecutionSnapshot)
        completedTrade.StopObservation = observation
        _simulationLastAction = $"{actionText} simulado {symbol}: P/L {tradePnl:+0.00;-0.00;0.00} USDT"
        If observation IsNot Nothing Then
            _simulationLastAction &= $" | disparo {observation.TriggerUtc:HH:mm:ss.fff} UTC @ {observation.TriggerPrice:G}, bid {If(observation.BestBid?.ToString(), "-")}, livro {If(observation.BookAgeMs?.ToString("0"), "-")} ms | execução {timestampUtc:HH:mm:ss.fff} UTC @ {exitPrice:G}"
        End If
        If protectedRemainder Then
            _simulationLastAction &= $" | restante protegido em {level.StopPrice:0.########}"
        End If
        If completedTrades IsNot Nothing Then completedTrades.Add(completedTrade)
        RegisterClosedTradeForRiskBrakeLocked(tradePnl, timestampUtc, configuration, If(exitReason, "TP_NIVEL"))

        If exitReason.Equals("SL_CONFIRMED", StringComparison.OrdinalIgnoreCase) OrElse
           exitReason.Equals("SL_EMERGENCY", StringComparison.OrdinalIgnoreCase) Then
            If exitReason = "SL_EMERGENCY" Then
                _gridEmergencyExits(symbol) = timestampUtc
                If configuration.GridStrongEmergencyReentry Then _backtestPendingEntries.Remove(symbol)
            End If
            _gridRecoveryEntryPrices(symbol) = position.EntryPrice
            Dim consecutiveStops = 0
            _gridConsecutiveStops.TryGetValue(symbol, consecutiveStops)
            consecutiveStops += 1
            _gridConsecutiveStops(symbol) = consecutiveStops
            If consecutiveStops >= 2 Then
                Dim pauseMinutes = Math.Max(1D, configuration.RiskBrakePauseMinutes)
                _gridBlockedUntilUtc(symbol) = timestampUtc.AddMinutes(CDbl(pauseMinutes))
                _simulationLastAction = $"GRID V2: {symbol} bloqueado após {consecutiveStops} stops por {pauseMinutes:0.#} min; aguardando recuperação."
            End If
        End If
        Return True
    End Function

    Private Shared Function IsGridRegimeDeteriorated(
        candles As IReadOnlyList(Of SpotBotPricePoint),
        configuration As SpotBotConfiguration) As Boolean

        If candles Is Nothing Then Return False

        Dim fastPeriod = Math.Max(2, configuration.GridV2FastEmaPeriod)
        Dim slowPeriod = Math.Max(fastPeriod + 1, configuration.GridV2SlowEmaPeriod)
        If candles.Count < slowPeriod + 3 Then Return False

        Dim latest = candles(candles.Count - 1).Close
        If latest <= 0D Then Return False

        Dim fast = CalculateGridEma(candles, fastPeriod)
        Dim slow = CalculateGridEma(candles, slowPeriod)
        Dim previousSlow = CalculateGridEma(candles.Take(candles.Count - 2).ToList(), slowPeriod)
        If slow <= 0D OrElse previousSlow <= 0D Then Return False

        Dim spreadPercent = Math.Abs(fast - slow) / latest * 100D
        Dim slopePercent = Math.Abs(slow - previousSlow) / previousSlow * 100D
        Return spreadPercent > Math.Max(0.01D, configuration.GridV2EmaMaxSpreadPercent) OrElse
               slopePercent > Math.Max(0.01D, configuration.GridV2EmaMaxSlopePercent)
    End Function

    Private Shared Function CalculateGridEma(
        candles As IReadOnlyList(Of SpotBotPricePoint),
        period As Integer) As Decimal

        If candles Is Nothing OrElse candles.Count = 0 Then Return 0D
        Dim smoothing = 2D / (period + 1D)
        Dim ema = candles(0).Close
        For index = 1 To candles.Count - 1
            ema = (candles(index).Close - ema) * smoothing + ema
        Next
        Return ema
    End Function

    Private Function UpdateDynamicStop(
        position As SimulationPosition,
        price As Decimal,
        configuration As SpotBotConfiguration,
        Optional closedCandles As IReadOnlyList(Of SpotBotPricePoint) = Nothing) As Boolean

        If position Is Nothing OrElse position.EntryPrice <= 0D OrElse price <= 0D Then Return False

        Dim slippagePercent = CalculateSimulationSlippagePercent(configuration, closedCandles)
        Dim feeRoundTripPercent = Math.Max(0.2D, Math.Max(0D, configuration.SimulationFeeRate) * 200D)
        Dim executionCostPercent = feeRoundTripPercent + (slippagePercent * 2D)
        Dim safetyOffsetPercent = Math.Max(0D, configuration.BreakEvenOffsetPercent)
        Dim minimumProtectedProfitPercent = executionCostPercent + safetyOffsetPercent

        If position.GridManaged Then
            EnsureGridLevelsLocked(position, configuration)
            Dim gridChanged = False
            For Each level In position.GridLevels
                If level Is Nothing OrElse level.Quantity <= 0D OrElse level.EntryPrice <= 0D Then Continue For
                Dim gridTriggerPercent = Math.Max(
                    Math.Max(0D, configuration.BreakEvenTriggerPercent),
                    minimumProtectedProfitPercent)
                Dim gridTriggerPrice = level.EntryPrice * (1D + gridTriggerPercent / 100D)
                If price < gridTriggerPrice Then Continue For

                Dim candidateStop = level.StopPrice
                If configuration.BreakEvenEnabled OrElse configuration.TrailingStopEnabled Then
                    Dim protectedStop = level.EntryPrice * (1D + minimumProtectedProfitPercent / 100D)
                    candidateStop = Math.Max(candidateStop, protectedStop)
                End If
                If configuration.TrailingStopEnabled AndAlso position.HighestPrice > 0D Then
                    Dim distancePercent = Math.Max(0.01D, configuration.TrailingStopDistancePercent)
                    candidateStop = Math.Max(candidateStop, position.HighestPrice * (1D - distancePercent / 100D))
                End If
                If candidateStop > level.StopPrice Then
                    level.StopPrice = candidateStop
                    gridChanged = True
                    _simulationLastAction = $"TRAIL {position.Symbol}: stop do nível ajustado para {candidateStop:0.########}"
                End If
            Next
            If gridChanged Then RefreshGridAggregateLocked(position)
            Return gridChanged
        End If

        Dim triggerPercent = Math.Max(
            Math.Max(0D, configuration.BreakEvenTriggerPercent),
            minimumProtectedProfitPercent)
        Dim triggerPrice = position.EntryPrice * (1D + triggerPercent / 100D)
        If price < triggerPrice Then Return False

        Dim changed = False
        If configuration.BreakEvenEnabled OrElse configuration.TrailingStopEnabled Then
            Dim breakEvenPrice = position.EntryPrice * (1D + minimumProtectedProfitPercent / 100D)
            If breakEvenPrice > position.StopPrice Then
                position.StopPrice = breakEvenPrice
                _simulationLastAction = $"BE {position.Symbol}: stop ajustado para {breakEvenPrice:0.########}"
                changed = True
            End If
        End If

        If configuration.TrailingStopEnabled AndAlso position.HighestPrice > 0D Then
            Dim distancePercent = Math.Max(0.01D, configuration.TrailingStopDistancePercent)
            Dim trailingPrice = position.HighestPrice * (1D - distancePercent / 100D)
            If trailingPrice > position.StopPrice Then
                position.StopPrice = trailingPrice
                _simulationLastAction = $"TRAIL {position.Symbol}: stop ajustado para {trailingPrice:0.########}"
                changed = True
            End If
        End If

        Return changed
    End Function

    Private Function CurrentRiskBrakeEquityLocked(configuration As SpotBotConfiguration) As Decimal
        Dim openValue = 0D
        For Each position In _simulationPositions.Values
            If position Is Nothing Then Continue For
            If configuration.RiskBrakeUseUnrealizedPnl Then
                openValue += Math.Max(0D, position.Quantity * position.LastPrice)
            Else
                openValue += Math.Max(0D, position.CostBasis)
            End If
        Next

        ' O saldo real continua sendo exibido normalmente, mas o P/L de
        ' fechamentos manuais é retirado desta métrica para não acionar o
        ' freio de sessão/profit-lock.
        Return Math.Max(0D, _simulationQuoteBalance + openValue - _riskBrakeManualRealizedPnl)
    End Function

    Private Sub UpdateRiskBrakeStateLocked(
        timestampUtc As DateTime,
        configuration As SpotBotConfiguration)

        If configuration Is Nothing OrElse Not configuration.RiskBrakeEnabled Then
            _riskBrakeState = SpotBotRiskBrakeState.Normal
            _riskBrakeReason = String.Empty
            Return
        End If

        Dim equity = CurrentRiskBrakeEquityLocked(configuration)
        If _riskBrakeSessionStartEquity <= 0D Then
            _riskBrakeSessionStartEquity = Math.Max(0D, configuration.SimulationStartingQuote)
        End If
        If _riskBrakePeakEquity <= 0D Then _riskBrakePeakEquity = _riskBrakeSessionStartEquity
        _riskBrakePeakEquity = Math.Max(_riskBrakePeakEquity, equity)

        If _riskBrakeState = SpotBotRiskBrakeState.Paused AndAlso
           timestampUtc >= _riskBrakePauseUntilUtc Then
            FinalizeRiskBrakeBlockedEntriesLocked(timestampUtc, configuration)
            _riskBrakeState = If(
                configuration.RiskBrakeProfitLockEnabled AndAlso
                _riskBrakePeakEquity >= _riskBrakeSessionStartEquity *
                    (1D + Math.Max(0D, configuration.RiskBrakeProfitLockTriggerPercent) / 100D),
                SpotBotRiskBrakeState.ProfitLockArmed,
                SpotBotRiskBrakeState.Normal)
            _riskBrakeLastPauseEndedUtc = timestampUtc
            _riskBrakePauseUntilUtc = DateTime.MinValue
            _riskBrakeReason = "Pausa por sequência encerrada; novas entradas liberadas."
            _simulationLastAction = "FREIO: pausa encerrada"
        End If

        If _riskBrakeState = SpotBotRiskBrakeState.HardStop Then Return

        Dim sessionLossPercent = Math.Max(0D, configuration.RiskBrakeSessionLossPercent)
        If sessionLossPercent > 0D AndAlso
           _riskBrakeSessionStartEquity > 0D AndAlso
           equity <= _riskBrakeSessionStartEquity * (1D - sessionLossPercent / 100D) Then
            _riskBrakeState = SpotBotRiskBrakeState.HardStop
            FinalizeRiskBrakeBlockedEntriesLocked(timestampUtc, configuration)
            BeginHandbrakeBitcoinRecoveryLocked()
            _riskBrakeReason = $"limite de perda da sessão atingido ({sessionLossPercent:0.##}%)."
            _simulationLastAction = "HANDBRAKE: " & _riskBrakeReason & " Aguardando recuperação confirmada do BTC."
            _running = False
            _restoredStatePending = True
            Return
        End If

        If configuration.RiskBrakeProfitLockEnabled AndAlso
           _riskBrakeSessionStartEquity > 0D Then
            Dim triggerPercent = Math.Max(0D, configuration.RiskBrakeProfitLockTriggerPercent)
            Dim peakGainPercent = (_riskBrakePeakEquity - _riskBrakeSessionStartEquity) /
                                  _riskBrakeSessionStartEquity * 100D
            If peakGainPercent >= triggerPercent AndAlso _riskBrakePeakEquity > _riskBrakeSessionStartEquity Then
                If _riskBrakeState = SpotBotRiskBrakeState.Normal Then
                    _riskBrakeState = SpotBotRiskBrakeState.ProfitLockArmed
                    _riskBrakeReason = $"trava de lucro armada em +{peakGainPercent:0.##}%."
                    _simulationLastAction = "FREIO: " & _riskBrakeReason
                End If

                Dim givebackPercent = Math.Min(100D, Math.Max(0D, configuration.RiskBrakeProfitGivebackPercent))
                Dim lockedFloor = _riskBrakeSessionStartEquity +
                                  (_riskBrakePeakEquity - _riskBrakeSessionStartEquity) *
                                  (1D - givebackPercent / 100D)
                If equity <= lockedFloor Then
                    _riskBrakeState = SpotBotRiskBrakeState.HardStop
                    FinalizeRiskBrakeBlockedEntriesLocked(timestampUtc, configuration)
                    BeginHandbrakeBitcoinRecoveryLocked()
                    _riskBrakeReason = $"trava de lucro acionada após devolver {givebackPercent:0.##}% do ganho máximo."
                    _simulationLastAction = "HANDBRAKE: " & _riskBrakeReason & " Aguardando recuperação confirmada do BTC."
                    _running = False
                    _restoredStatePending = True
                End If
            End If
        End If
    End Sub

    Private Sub BeginHandbrakeBitcoinRecoveryLocked()
        Dim latestCandle As SpotBotPricePoint = Nothing
        If _bitcoinDailyCandleHistory.Count > 0 Then
            latestCandle = _bitcoinDailyCandleHistory(_bitcoinDailyCandleHistory.Count - 1)
        End If
        BeginBitcoinReversalTrackingLocked(latestCandle)
    End Sub

    Private Sub UpdateRiskBrakeBlockedCandidatePriceLocked(symbol As String, price As Decimal)
        If String.IsNullOrWhiteSpace(symbol) OrElse price <= 0D Then Return

        Dim candidate As RiskBrakeBlockedEntryObservation = Nothing
        If _riskBrakeBlockedCandidates.TryGetValue(symbol, candidate) AndAlso candidate IsNot Nothing Then
            If candidate.LowestObservedPrice <= 0D Then
                candidate.LowestObservedPrice = price
            Else
                candidate.LowestObservedPrice = Math.Min(candidate.LowestObservedPrice, price)
            End If
        End If
    End Sub

    Private Sub RegisterRiskBrakeBlockedEntryLocked(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        signal As SpotBotSignal,
        configuration As SpotBotConfiguration)

        If String.IsNullOrWhiteSpace(symbol) OrElse
           price <= 0D OrElse
           signal Is Nothing OrElse
           signal.Direction <> SpotBotSignalDirection.Buy OrElse
           configuration Is Nothing OrElse
           Not IsRiskBrakeEntryBlockedLocked(timestampUtc) Then
            Return
        End If

        Dim executionPrice = If(signal.EntryPrice > 0D, signal.EntryPrice, price)
        If executionPrice <= 0D Then Return

        Dim feeRate = Math.Max(0D, configuration.SimulationFeeRate)
        Dim notional As Decimal
        If signal.GridManaged Then
            notional = CalculateGridNotionalLocked(executionPrice, signal.StopPrice, configuration, Nothing)
        Else
            Dim allocationPercent = Math.Min(100D, Math.Max(0D, configuration.SimulationAllocationPercent))
            Dim requestedNotional = _simulationQuoteBalance * allocationPercent / 100D
            notional = Math.Min(requestedNotional, _simulationQuoteBalance / (1D + feeRate))
        End If

        If notional <= 0D Then Return

        Dim candidate As RiskBrakeBlockedEntryObservation = Nothing
        If _riskBrakeBlockedCandidates.TryGetValue(symbol, candidate) AndAlso candidate IsNot Nothing Then
            UpdateRiskBrakeBlockedCandidatePriceLocked(symbol, price)
            Return
        End If

        _riskBrakeBlockedCandidates(symbol) = New RiskBrakeBlockedEntryObservation With {
            .Symbol = symbol,
            .EntryPrice = executionPrice,
            .Quantity = notional / executionPrice,
            .LowestObservedPrice = Math.Min(executionPrice, price),
            .FirstObservedAtUtc = timestampUtc
        }
        _riskBrakeBlockedEntries += 1
    End Sub

    Private Sub FinalizeRiskBrakeBlockedEntriesLocked(
        timestampUtc As DateTime,
        configuration As SpotBotConfiguration)

        If _riskBrakeBlockedCandidates.Count = 0 Then Return

        Dim feeRate = Math.Max(0D, If(configuration Is Nothing, 0D, configuration.SimulationFeeRate))
        For Each candidate In _riskBrakeBlockedCandidates.Values
            If candidate Is Nothing OrElse candidate.Quantity <= 0D OrElse candidate.EntryPrice <= 0D Then Continue For

            ' Estimativa conservadora: entrada no primeiro sinal bloqueado e saída
            ' no menor preço observado durante a pausa, descontando as duas taxas.
            Dim lowestPrice = If(candidate.LowestObservedPrice > 0D, candidate.LowestObservedPrice, candidate.EntryPrice)
            Dim grossAvoidedLoss = Math.Max(0D, candidate.EntryPrice - lowestPrice) * candidate.Quantity
            Dim roundTripFees = (candidate.EntryPrice * candidate.Quantity + lowestPrice * candidate.Quantity) * feeRate
            _riskBrakeEstimatedAvoidedPnl += Math.Max(0D, grossAvoidedLoss - roundTripFees)
        Next

        _riskBrakeBlockedCandidates.Clear()
    End Sub

    Private Function CurrentRiskBrakeBlockedCandidatesEstimateLocked(
        configuration As SpotBotConfiguration) As Decimal

        If _riskBrakeBlockedCandidates.Count = 0 Then Return 0D

        Dim feeRate = Math.Max(0D, If(configuration Is Nothing, 0D, configuration.SimulationFeeRate))
        Dim estimate = 0D
        For Each candidate In _riskBrakeBlockedCandidates.Values
            If candidate Is Nothing OrElse candidate.Quantity <= 0D OrElse candidate.EntryPrice <= 0D Then Continue For

            Dim lowestPrice = If(candidate.LowestObservedPrice > 0D, candidate.LowestObservedPrice, candidate.EntryPrice)
            Dim grossAvoidedLoss = Math.Max(0D, candidate.EntryPrice - lowestPrice) * candidate.Quantity
            Dim roundTripFees = (candidate.EntryPrice * candidate.Quantity + lowestPrice * candidate.Quantity) * feeRate
            estimate += Math.Max(0D, grossAvoidedLoss - roundTripFees)
        Next

        Return estimate
    End Function

    Private Function IsRiskBrakeEntryBlockedLocked(timestampUtc As DateTime) As Boolean
        If _riskBrakeState = SpotBotRiskBrakeState.HardStop Then Return True
        If _riskBrakeState <> SpotBotRiskBrakeState.Paused Then Return False
        Return _riskBrakePauseUntilUtc <= DateTime.MinValue OrElse timestampUtc < _riskBrakePauseUntilUtc
    End Function

    Private Sub RegisterClosedTradeForRiskBrakeLocked(
        tradePnl As Decimal,
        timestampUtc As DateTime,
        configuration As SpotBotConfiguration,
        exitReason As String)

        ' Fechamentos solicitados pelo usuário não representam uma falha da
        ' estratégia. Portanto, não entram na sequência de perdas/ganhos que
        ' arma o freio; o contador permanece como estava.
        If String.Equals(exitReason, "MANUAL", StringComparison.OrdinalIgnoreCase) Then
            _riskBrakeManualRealizedPnl += tradePnl
            Return
        End If

        If configuration Is Nothing OrElse Not configuration.RiskBrakeEnabled OrElse
           _riskBrakeState = SpotBotRiskBrakeState.HardStop Then Return

        If tradePnl < 0D Then
            _riskBrakeConsecutiveLosses += 1
        ElseIf tradePnl > 0D Then
            _riskBrakeConsecutiveLosses = 0
        End If

        Dim maximumLosses = Math.Max(0, configuration.RiskBrakeMaxConsecutiveLosses)
        If maximumLosses > 0 AndAlso
           _riskBrakeConsecutiveLosses >= maximumLosses AndAlso
           _riskBrakeState <> SpotBotRiskBrakeState.Paused Then
            _riskBrakeState = SpotBotRiskBrakeState.Paused
            _riskBrakePauseUntilUtc = timestampUtc.AddMinutes(CDbl(Math.Max(1D, configuration.RiskBrakePauseMinutes)))
            _riskBrakePauseCount += 1
            _riskBrakeLastPauseStartedUtc = timestampUtc
            _riskBrakeReason = $"sequência de {_riskBrakeConsecutiveLosses} perdas; pausa até {_riskBrakePauseUntilUtc.ToLocalTime():HH:mm:ss}."
            _simulationLastAction = "FREIO: " & _riskBrakeReason
        End If
    End Sub

    Private Function CloseSimulationPositionsOnHardStopLocked(
        observedSymbol As String,
        timestampUtc As DateTime,
        configuration As SpotBotConfiguration,
        completedTrades As List(Of SpotBotSimulationTrade)) As Integer

        Dim symbols = _simulationPositions.Keys.ToList()
        Dim closedCount = 0
        Dim observedBook = _activeExecutionSnapshot
        Dim observedVolume = _activeCandleVolume
        Try
            For Each symbol In symbols
                Dim position As SimulationPosition = Nothing
                If Not _simulationPositions.TryGetValue(symbol, position) OrElse position Is Nothing OrElse position.LastPrice <= 0D Then Continue For
                Dim isObservedSymbol = String.Equals(symbol, observedSymbol, StringComparison.OrdinalIgnoreCase)
                _activeExecutionSnapshot = If(isObservedSymbol, observedBook, Nothing)
                _activeCandleVolume = If(isObservedSymbol, observedVolume, 0D)
                If CloseSimulationPosition(symbol, position.LastPrice, timestampUtc, position, configuration, "FREIO", completedTrades, bypassLatency:=True) Then
                    closedCount += 1
                End If
            Next
        Finally
            _activeExecutionSnapshot = observedBook
            _activeCandleVolume = observedVolume
        End Try

        _simulationLastAction = If(
            closedCount > 0,
            $"HANDBRAKE: {closedCount} posição(ões) encerrada(s); execução pausada.",
            "HANDBRAKE: nenhuma posição aberta para encerrar; execução pausada.")
        Return closedCount
    End Function

    Private Function CloseSimulationPosition(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        position As SimulationPosition,
        configuration As SpotBotConfiguration,
        exitReason As String,
        completedTrades As List(Of SpotBotSimulationTrade),
        Optional closedCandles As IReadOnlyList(Of SpotBotPricePoint) = Nothing,
        Optional bypassLatency As Boolean = False,
        Optional observation As SpotBotStopObservation = Nothing) As Boolean

        If position Is Nothing OrElse position.Quantity <= 0D Then Return False
        If observation Is Nothing AndAlso exitReason.StartsWith("SL", StringComparison.OrdinalIgnoreCase) Then
            observation = ObserveStop(timestampUtc, price, _activeExecutionSnapshot)
        End If
        If Not bypassLatency AndAlso QueuePendingBacktestExitLocked(
                symbol,
                timestampUtc,
                exitReason,
                position.Quantity,
                0D,
                configuration, observation) Then
            Return False
        End If
        Dim feeRate = GetSimulationFeeRate(configuration)
        Dim exitPrice = ApplySimulationExitSlippage(price, configuration, closedCandles, _activeExecutionSnapshot)
        If exitPrice <= 0D Then Return False
        Dim requestedNotional = position.Quantity * exitPrice
        Dim liquidityNotional = LimitSimulationNotionalByExecution(
            requestedNotional,
            exitPrice,
            configuration,
            closedCandles,
            False)
        Dim filledNotional = liquidityNotional
        If Not TryPrepareSimulationOrderLocked(
                symbol,
                timestampUtc,
                "SELL",
                requestedNotional,
                liquidityNotional,
                configuration,
                filledNotional,
                exitPrice) Then
            Return False
        End If
        Dim quantityToClose = Math.Min(position.Quantity, filledNotional / exitPrice)
        If quantityToClose <= 0D Then Return False
        Dim proportion = If(position.Quantity <= 0D, 1D, quantityToClose / position.Quantity)
        Dim costBasis = position.CostBasis * proportion
        Dim gross = quantityToClose * exitPrice
        Dim fee = gross * feeRate
        Dim net = gross - fee
        Dim tradePnl = net - costBasis

        Dim completedTrade = New SpotBotSimulationTrade With {
            .Symbol = symbol,
            .Strategy = If(position.Strategy, String.Empty),
            .ExitReason = If(exitReason, String.Empty),
            .Quantity = quantityToClose,
            .EntryPrice = position.EntryPrice,
            .ExitPrice = exitPrice,
            .CostBasis = costBasis,
            .GrossProceeds = gross,
            .Fees = fee,
            .Pnl = tradePnl,
            .SupportPrice = position.SupportPrice,
            .InitialStopPrice = position.InitialStopPrice,
            .ExitStopPrice = position.StopPrice,
            .OpenedAtUtc = position.EntryTimestampUtc,
            .ClosedAtUtc = timestampUtc
        }

        _simulationQuoteBalance += net
        _simulationRealizedPnl += tradePnl
        _simulationCompletedTrades += 1
        If tradePnl > 0D Then
            _simulationWinningTrades += 1
        ElseIf tradePnl < 0D Then
            _simulationLosingTrades += 1
        End If

        position.Quantity -= quantityToClose
        position.CostBasis = Math.Max(0D, position.CostBasis - costBasis)
        position.LastPrice = exitPrice
        If position.GridManaged AndAlso position.GridLevels.Count > 0 Then
            ' Uma venda da posição inteira reduz cada nível na mesma
            ' proporção em que o custo médio foi baixado.
            Dim remainingFraction = 1D - proportion
            For Each level In position.GridLevels
                level.Quantity *= remainingFraction
                level.CostBasis *= remainingFraction
            Next
            If remainingFraction = 0D Then position.GridLevels.Clear()
            RefreshGridAggregateLocked(position)
        End If
        If position.Quantity <= 0.0000000001D Then
            _simulationPositions.Remove(symbol)
            _lastExits(symbol) = timestampUtc
        End If
        Dim actionText = If(exitReason.Equals("TP", StringComparison.OrdinalIgnoreCase),
                            "TP",
                            If(exitReason.Equals("SL", StringComparison.OrdinalIgnoreCase) OrElse
                               exitReason.Equals("SL_CONFIRMED", StringComparison.OrdinalIgnoreCase) OrElse
                               exitReason.Equals("SL_EMERGENCY", StringComparison.OrdinalIgnoreCase),
                               If(exitReason.Equals("SL_EMERGENCY", StringComparison.OrdinalIgnoreCase), "SL emergência", "SL confirmado"),
                               If(exitReason.Equals("MANUAL", StringComparison.OrdinalIgnoreCase),
                                  "MANUAL",
                                  If(exitReason.Equals("TEMPO", StringComparison.OrdinalIgnoreCase),
                                     "TEMPO",
                                         If(exitReason.Equals("REGIME", StringComparison.OrdinalIgnoreCase),
                                            "REGIME",
                                            If(exitReason.Equals("FREIO", StringComparison.OrdinalIgnoreCase), "HANDBRAKE", "VENDA"))))))
        CaptureTradeExitBook(completedTrade, price, timestampUtc, _activeExecutionSnapshot)
        completedTrade.StopObservation = observation
        _simulationLastAction = $"{actionText} simulado {symbol}: P/L {tradePnl:+0.00;-0.00;0.00} USDT"
        If observation IsNot Nothing Then
            _simulationLastAction &= $" | disparo {observation.TriggerUtc:HH:mm:ss.fff} UTC @ {observation.TriggerPrice:G}, bid {If(observation.BestBid?.ToString(), "-")}, livro {If(observation.BookAgeMs?.ToString("0"), "-")} ms | execução {timestampUtc:HH:mm:ss.fff} UTC @ {exitPrice:G}"
        End If
        If completedTrades IsNot Nothing Then completedTrades.Add(completedTrade)
        RegisterClosedTradeForRiskBrakeLocked(tradePnl, timestampUtc, configuration, exitReason)

        If position.GridManaged AndAlso
           (exitReason.Equals("SL", StringComparison.OrdinalIgnoreCase) OrElse
            exitReason.Equals("SL_CONFIRMED", StringComparison.OrdinalIgnoreCase) OrElse
            exitReason.Equals("SL_EMERGENCY", StringComparison.OrdinalIgnoreCase)) Then
            If exitReason = "SL_EMERGENCY" Then
                _gridEmergencyExits(symbol) = timestampUtc
                If configuration.GridStrongEmergencyReentry Then _backtestPendingEntries.Remove(symbol)
            End If
            _gridRecoveryEntryPrices(symbol) = position.EntryPrice
            Dim consecutiveStops = 0
            _gridConsecutiveStops.TryGetValue(symbol, consecutiveStops)
            consecutiveStops += 1
            _gridConsecutiveStops(symbol) = consecutiveStops

            If consecutiveStops >= 2 Then
                Dim pauseMinutes = Math.Max(1D, configuration.RiskBrakePauseMinutes)
                _gridBlockedUntilUtc(symbol) = timestampUtc.AddMinutes(CDbl(pauseMinutes))
                _simulationLastAction = $"GRID V2: {symbol} bloqueado após {consecutiveStops} stops por {pauseMinutes:0.#} min; aguardando recuperação."
                Debug.WriteLine($"[GRID V2] {symbol}: bloqueio temporário após {consecutiveStops} stops consecutivos até {_gridBlockedUntilUtc(symbol).ToLocalTime():yyyy-MM-dd HH:mm:ss}.")
            End If
        ElseIf position.GridManaged Then
            _gridRecoveryEntryPrices.Remove(symbol)
            _gridConsecutiveStops.Remove(symbol)
            _gridBlockedUntilUtc.Remove(symbol)
        End If
        Return True
    End Function

    Friend Shared Function ObserveStop(atUtc As DateTime, price As Decimal, book As SpotBotExecutionSnapshot) As SpotBotStopObservation
        Dim result As New SpotBotStopObservation With {.TriggerUtc = atUtc, .TriggerPrice = price}
        If book IsNot Nothing AndAlso book.BidPrice > 0D Then
            result.BestBid = book.BidPrice
            If book.BidDepthQuote > 0D Then result.BidDepthQuote = book.BidDepthQuote
            result.BookAgeMs = ExecutionBookAgeMs(book, atUtc)
        End If
        Return result
    End Function

    Private Shared Sub CaptureTradeExitBook(trade As SpotBotSimulationTrade, price As Decimal, atUtc As DateTime,
                                            book As SpotBotExecutionSnapshot)
        trade.ExitReferencePrice = price
        If book Is Nothing OrElse book.BidPrice <= 0D Then Return
        trade.ExitBid = book.BidPrice
        If book.BidDepthQuote > 0D Then trade.ExitBidDepthQuote = book.BidDepthQuote
        trade.ExitBookAgeMs = ExecutionBookAgeMs(book, atUtc)
    End Sub

    Private Shared Function ExecutionBookAgeMs(book As SpotBotExecutionSnapshot, atUtc As DateTime) As Double?
        If book.CapturedAtUtc = DateTime.MinValue OrElse book.CapturedAtUtc > atUtc Then Return Nothing
        Return (atUtc - book.CapturedAtUtc).TotalMilliseconds
    End Function

    Private Function QueuePendingBacktestExitLocked(
        symbol As String,
        queuedAtUtc As DateTime,
        exitReason As String,
        quantity As Decimal,
        gridLevelEntryPrice As Decimal,
        configuration As SpotBotConfiguration, observation As SpotBotStopObservation) As Boolean

        If configuration Is Nothing OrElse
           Not configuration.SimulationApplyLatencyToExits OrElse
           configuration.SimulationExitExecutionDelaySeconds <= 0 OrElse
           String.IsNullOrWhiteSpace(symbol) Then
            Return False
        End If

        If _backtestPendingExits.ContainsKey(symbol) Then Return True
        _backtestPendingExits(symbol) = New PendingBacktestExit With {
            .Symbol = symbol,
            .Observation = observation,
            .QueuedAtUtc = queuedAtUtc,
            .DueAtUtc = queuedAtUtc.AddSeconds(configuration.SimulationExitExecutionDelaySeconds),
            .ExitReason = If(exitReason, "SAIDA"),
            .Quantity = Math.Max(0D, quantity),
            .GridLevelEntryPrice = Math.Max(0D, gridLevelEntryPrice)}
        _simulationLastAction = $"BACKTEST: saída {symbol} aguardando {configuration.SimulationExitExecutionDelaySeconds}s de latência"
        Return True
    End Function

    Private Sub ProcessPendingBacktestExitsLocked(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        configuration As SpotBotConfiguration,
        completedTrades As List(Of SpotBotSimulationTrade),
        closedCandles As IReadOnlyList(Of SpotBotPricePoint))

        Dim pending As PendingBacktestExit = Nothing
        If Not _backtestPendingExits.TryGetValue(symbol, pending) OrElse pending.DueAtUtc > timestampUtc Then Return
        _backtestPendingExits.Remove(symbol)

        Dim position As SimulationPosition = Nothing
        If Not _simulationPositions.TryGetValue(symbol, position) OrElse position Is Nothing Then Return
        If pending.GridLevelEntryPrice > 0D Then
            Dim level = position.GridLevels?.FirstOrDefault(
                Function(item) item IsNot Nothing AndAlso
                               Math.Abs(item.EntryPrice - pending.GridLevelEntryPrice) <= Math.Max(0.0000000001D, item.EntryPrice * 0.0000001D))
            If level Is Nothing Then Return
            CloseGridLevelQuantityLocked(symbol, price, timestampUtc, position, level,
                                         Math.Min(level.Quantity, pending.Quantity), configuration,
                                         pending.ExitReason, completedTrades, closedCandles, bypassLatency:=True, observation:=pending.Observation)
            Return
        End If

        CloseSimulationPosition(symbol, price, timestampUtc, position, configuration,
                                pending.ExitReason, completedTrades, closedCandles, bypassLatency:=True, observation:=pending.Observation)
    End Sub

    Private Sub CloseSimulationPositionPartially(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        position As SimulationPosition,
        configuration As SpotBotConfiguration,
        completedTrades As List(Of SpotBotSimulationTrade))

        If position Is Nothing OrElse position.Quantity <= 0D Then Return

        Dim levelCount = Math.Max(1, position.GridLevelCount)
        Dim quantity = If(levelCount <= 1, position.Quantity, position.Quantity / levelCount)
        quantity = Math.Min(position.Quantity, quantity)
        Dim proportion = If(position.Quantity = 0D, 1D, quantity / position.Quantity)
        Dim costBasis = position.CostBasis * proportion
        Dim fee = quantity * price * Math.Max(0D, configuration.SimulationFeeRate)
        Dim gross = quantity * price
        Dim net = gross - fee
        Dim tradePnl = net - costBasis

        Dim completedTrade = New SpotBotSimulationTrade With {
            .Symbol = symbol,
            .Strategy = If(position.Strategy, String.Empty),
            .ExitReason = "VENDA_PARCIAL",
            .ExitReferencePrice = price,
            .Quantity = quantity,
            .EntryPrice = position.EntryPrice,
            .ExitPrice = price,
            .CostBasis = costBasis,
            .GrossProceeds = gross,
            .Fees = fee,
            .Pnl = tradePnl,
            .SupportPrice = position.SupportPrice,
            .InitialStopPrice = position.InitialStopPrice,
            .ExitStopPrice = position.StopPrice,
            .OpenedAtUtc = position.EntryTimestampUtc,
            .ClosedAtUtc = timestampUtc
        }

        _simulationQuoteBalance += net
        _simulationRealizedPnl += tradePnl
        _simulationCompletedTrades += 1
        If tradePnl > 0D Then
            _simulationWinningTrades += 1
        ElseIf tradePnl < 0D Then
            _simulationLosingTrades += 1
        End If

        position.Quantity -= quantity
        position.CostBasis -= costBasis
        position.GridLevelCount = Math.Max(0, levelCount - 1)
        If position.Quantity <= 0.0000000001D OrElse position.GridLevelCount <= 0 Then
            _simulationPositions.Remove(symbol)
        End If

        _simulationLastAction = $"VENDA parcial grid {symbol}: P/L {tradePnl:+0.00;-0.00;0.00} USDT"
        If completedTrades IsNot Nothing Then completedTrades.Add(completedTrade)
        RegisterClosedTradeForRiskBrakeLocked(tradePnl, timestampUtc, configuration, "VENDA_PARCIAL")
        If position.GridManaged Then
            _gridRecoveryEntryPrices.Remove(symbol)
            _gridConsecutiveStops.Remove(symbol)
            _gridBlockedUntilUtc.Remove(symbol)
        End If
    End Sub

    Private Sub ResetSimulationLocked()
        _simulationPositions.Clear()
        _backtestPendingEntries.Clear()
        _backtestPendingExits.Clear()
        _lastCompletedTrades.Clear()
        _lastExits.Clear()
        _gridEmergencyExits.Clear()
        _gridRecoveryEntryPrices.Clear()
        _gridConsecutiveStops.Clear()
        _gridBlockedUntilUtc.Clear()
        _riskBrakeBlockedCandidates.Clear()
        _simulationQuoteBalance = Math.Max(0D, _configuration.SimulationStartingQuote)
        _simulationRealizedPnl = 0D
        _simulationCompletedTrades = 0
        _simulationWinningTrades = 0
        _simulationLosingTrades = 0
        _simulationRequestedOrders = 0
        _simulationFilledOrders = 0
        _simulationRejectedOrders = 0
        _simulationPartialFills = 0
        _gridEntryDiagnostics.Clear()
        _gridDiagnosticMinute.Clear()
        _simulationLastAction = "Carteira virtual reiniciada"
        _riskBrakeState = SpotBotRiskBrakeState.Normal
        _riskBrakeSessionStartEquity = _simulationQuoteBalance
        _riskBrakeManualRealizedPnl = 0D
        _riskBrakePeakEquity = _simulationQuoteBalance
        _riskBrakeConsecutiveLosses = 0
        _riskBrakePauseUntilUtc = DateTime.MinValue
        _riskBrakeReason = String.Empty
        _riskBrakeBlockedEntries = 0
        _riskBrakeEstimatedAvoidedPnl = 0D
        _riskBrakePauseCount = 0
        _riskBrakeLastPauseStartedUtc = DateTime.MinValue
        _riskBrakeLastPauseEndedUtc = DateTime.MinValue
        _bitcoinReversalConfirmed = True
        _bitcoinReversalLowestPrice = 0D
        _bitcoinReversalRecoveryCount = 0
        _bitcoinReversalLastCandleUtc = DateTime.MinValue
    End Sub

    Private Sub RestoreSimulationLocked(state As SpotBotPersistedSimulationState)
        If state Is Nothing OrElse state.Snapshot Is Nothing Then
            Return
        End If

        _restoredConfigurationLoaded = True
        _configuration.SimulationStartingQuote = Math.Max(0D, state.Snapshot.StartingQuote)
        _configuration.EnabledStrategies.Clear()
        For Each strategy In state.EnabledStrategies
            _configuration.EnabledStrategies.Add(strategy)
        Next
        Dim legacyBtcMildDecline = _configuration.EnabledStrategies.Remove(SpotBotStrategyKind.BtcMildDeclinePullback)
        If legacyBtcMildDecline Then
            _configuration.EnabledStrategies.Add(SpotBotStrategyKind.GridAdaptive)
        End If
        _configuration.CombinationMode = state.CombinationMode
        _configuration.RequiredConfirmations = Math.Max(1, state.RequiredConfirmations)
        _configuration.TakeProfitPercent = Math.Max(0D, state.TakeProfitPercent)
        _configuration.StopLossPercent = Math.Max(0D, state.StopLossPercent)
        _configuration.BollingerPeriod = Math.Max(2, state.BollingerPeriod)
        _configuration.BollingerStandardDeviations = Math.Max(0.1D, state.BollingerStandardDeviations)
        _configuration.BollingerCandleMinutes = If(state.BollingerCandleMinutes = 240, 240, 1440)
        _configuration.SimulationAllocationPercent = Math.Max(0D, Math.Min(100D, state.AllocationPercent))
        _configuration.SimulationFeeRate = Math.Max(0D, state.FeeRate)
        _configuration.SimulationSlippagePercent = Math.Min(5D, Math.Max(0D, state.SlippagePercent))
        Dim persistedExecution = If(state.SimulationExecutionSettings,
                                    New SpotBotSimulationExecutionSettings())
        _configuration.SimulationSpreadPercent = Math.Max(0D, persistedExecution.SpreadPercent)
        _configuration.SimulationExecutionDelaySeconds = Math.Max(0, persistedExecution.ExecutionDelaySeconds)
        _configuration.SimulationDynamicSlippageEnabled = persistedExecution.DynamicSlippageEnabled
        _configuration.SimulationDynamicSlippageMultiplier = Math.Max(0D, persistedExecution.DynamicSlippageMultiplier)
        _configuration.SimulationMaximumSlippagePercent = Math.Max(0D, persistedExecution.MaximumSlippagePercent)
        _configuration.SimulationVolumeParticipationPercent = Math.Max(0D, persistedExecution.VolumeParticipationPercent)
        _configuration.SimulationOrderRejectionPercent = Math.Max(0D, persistedExecution.OrderRejectionPercent)
        _configuration.SimulationPartialFillEnabled = persistedExecution.PartialFillEnabled
        _configuration.SimulationPartialFillProbabilityPercent = Math.Max(0D, persistedExecution.PartialFillProbabilityPercent)
        _configuration.SimulationMinimumFillPercent = Math.Max(1D, persistedExecution.MinimumFillPercent)
        _configuration.SimulationExitExecutionDelaySeconds = Math.Max(0, persistedExecution.ExitExecutionDelaySeconds)
        _configuration.SimulationApplyLatencyToExits = persistedExecution.ApplyLatencyToExits
        _configuration.SimulationUseExecutionBook = persistedExecution.UseExecutionBook
        _configuration.SimulationPriceTickSize = Math.Max(0D, persistedExecution.PriceTickSize)
        _configuration.SimulationQuantityStep = Math.Max(0D, persistedExecution.QuantityStep)
        _configuration.SimulationMinimumNotional = Math.Max(0D, persistedExecution.MinimumNotional)
        _configuration.SimulationMakerFeeRate = Math.Max(0D, persistedExecution.MakerFeeRate)
        _configuration.SimulationTakerFeeRate = Math.Max(0D, persistedExecution.TakerFeeRate)
        _configuration.SimulationUseTakerFee = persistedExecution.UseTakerFee
        _configuration.ProtectiveOrdersEnabled = persistedExecution.ProtectiveOrdersEnabled
        _configuration.ProtectiveOrdersRequireExplicitApproval = persistedExecution.ProtectiveOrdersRequireExplicitApproval
        _configuration.ProtectiveOrdersExchange = If(String.IsNullOrWhiteSpace(persistedExecution.ProtectiveOrdersExchange),
                                                     "BINANCE",
                                                     persistedExecution.ProtectiveOrdersExchange.Trim().ToUpperInvariant())
        _configuration.PaperTradingCheckpointSeconds = Math.Max(10, persistedExecution.PaperTradingCheckpointSeconds)
        _configuration.BreakEvenEnabled = state.BreakEvenEnabled
        _configuration.BreakEvenTriggerPercent = Math.Max(0D, state.BreakEvenTriggerPercent)
        _configuration.BreakEvenOffsetPercent = Math.Max(0D, state.BreakEvenOffsetPercent)
        _configuration.TrailingStopEnabled = state.TrailingStopEnabled
        _configuration.TrailingStopDistancePercent = Math.Max(0.01D, state.TrailingStopDistancePercent)
        _configuration.RiskBrakeEnabled = state.RiskBrakeEnabled
        _configuration.RiskBrakeSessionLossPercent = Math.Max(0D, state.RiskBrakeSessionLossPercent)
        _configuration.RiskBrakeProfitLockEnabled = state.RiskBrakeProfitLockEnabled
        _configuration.RiskBrakeProfitLockTriggerPercent = Math.Max(0D, state.RiskBrakeProfitLockTriggerPercent)
        _configuration.RiskBrakeProfitGivebackPercent = Math.Min(100D, Math.Max(0D, state.RiskBrakeProfitGivebackPercent))
        _configuration.RiskBrakeMaxConsecutiveLosses = Math.Max(0, state.RiskBrakeMaxConsecutiveLosses)
        _configuration.RiskBrakePauseMinutes = Math.Max(1D, state.RiskBrakePauseMinutes)
        _configuration.RiskBrakeClosePositionsOnHardStop = state.RiskBrakeClosePositionsOnHardStop
        _configuration.RiskBrakeUseUnrealizedPnl = state.RiskBrakeUseUnrealizedPnl
        _configuration.PostExitCooldownMinutes = Math.Max(0D, state.PostExitCooldownMinutes)
        _configuration.NewPositionProfitGateEnabled = state.NewPositionProfitGateEnabled
        _configuration.MinimumNetProfitBeforeNewPositionPercent = Math.Max(0D, state.MinimumNetProfitBeforeNewPositionPercent)
        _configuration.NewPositionProfitGateFreePositions = Math.Max(0, state.NewPositionProfitGateFreePositions)
        _configuration.GridV2UseNearestSupportStop = state.GridV2UseNearestSupportStop
        _configuration.GridV2SupportBufferAtr = Math.Max(0D, state.GridV2SupportBufferAtr)
        _configuration.GridV2MinimumStopPercent = Math.Max(1.5D, state.GridV2MinimumStopPercent)
        _configuration.GridV2MaximumStopPercent = Math.Max(
            _configuration.GridV2MinimumStopPercent,
            Math.Min(2D, state.GridV2MaximumStopPercent))
        _configuration.GridV2MinimumSupportDistancePercent = Math.Max(0.8D, state.GridV2MinimumSupportDistancePercent)
        _configuration.GridV2StopConfirmationEnabled = state.GridV2StopConfirmationEnabled
        _configuration.GridV2StopConfirmationCandles = Math.Max(1, state.GridV2StopConfirmationCandles)
        _configuration.GridV2StopEmergencyBufferPercent = Math.Max(0D, state.GridV2StopEmergencyBufferPercent)
        _configuration.GridV2MaxExposurePercent = Math.Min(100D, Math.Max(0D, state.GridV2MaxExposurePercent))
        _configuration.GridV2RequireRejection = state.GridV2RequireRejection
        _configuration.GridV2RiskPerTradePercent = Math.Min(100D, Math.Max(0D, state.GridV2RiskPerTradePercent))
        _configuration.GridV2ReserveQuotePercent = Math.Min(95D, Math.Max(0D, state.GridV2ReserveQuotePercent))
        _configuration.GridV2MaxLevels = Math.Max(1, state.GridV2MaxLevels)
        _configuration.GridV2MaximumHoldingMinutes = Math.Max(0, state.GridV2MaximumHoldingMinutes)
        _configuration.GridV2RegimeExitEnabled = state.GridV2RegimeExitEnabled
        _configuration.GridV2ProgressiveExposureEnabled = state.GridV2ProgressiveExposureEnabled
        _configuration.GridV2ProgressiveExposureReductionPercent = Math.Min(100D, Math.Max(0D, state.GridV2ProgressiveExposureReductionPercent))
        _configuration.GridV2PartialExitPercent = Math.Min(100D, Math.Max(1D, state.GridV2PartialExitPercent))
        _configuration.GridV2RegimeReductionPercent = Math.Min(100D, Math.Max(1D, state.GridV2RegimeReductionPercent))
        _configuration.GridV2TimeReductionPercent = Math.Min(100D, Math.Max(1D, state.GridV2TimeReductionPercent))
        _configuration.GridStrongEmergencyReentry = persistedExecution.GridStrongEmergencyReentry
        _configuration.GridV2MacroFilterEnabled = state.GridV2MacroFilterEnabled
        _configuration.GridV2BtcMildDeclineEnabled = state.GridV2BtcMildDeclineEnabled OrElse legacyBtcMildDecline
        _configuration.GridV2BtcMildDeclineMinimumPercent = Math.Max(0.1D, state.GridV2BtcMildDeclineMinimumPercent)
        _configuration.GridV2BtcMildDeclineMaximumPercent = Math.Max(
            _configuration.GridV2BtcMildDeclineMinimumPercent,
            state.GridV2BtcMildDeclineMaximumPercent)
        _configuration.BitcoinFlushProtectionEnabled = state.BitcoinFlushProtectionEnabled
        _configuration.BitcoinFlushLookbackMinutes = Math.Max(2, state.BitcoinFlushLookbackMinutes)
        _configuration.BitcoinFlushDropPercent = Math.Max(0.1D, state.BitcoinFlushDropPercent)
        _configuration.BitcoinFlushCandleDropPercent = Math.Max(0.1D, state.BitcoinFlushCandleDropPercent)
        _configuration.BitcoinFlushVolumeMultiplier = Math.Max(1.1D, state.BitcoinFlushVolumeMultiplier)
        _configuration.BitcoinFlushVolumeLookback = Math.Max(5, state.BitcoinFlushVolumeLookback)
        _configuration.BitcoinFlushPauseMinutes = Math.Max(1D, state.BitcoinFlushPauseMinutes)
        _configuration.BitcoinDailyProtectionEnabled = state.BitcoinDailyProtectionEnabled
        _configuration.BitcoinDailyDropPercent = Math.Max(0.1D, state.BitcoinDailyDropPercent)
        _configuration.BitcoinDailyDrawdownPercent = Math.Max(0.1D, state.BitcoinDailyDrawdownPercent)
        _simulationQuoteBalance = Math.Max(0D, state.Snapshot.QuoteBalance)
        _simulationRealizedPnl = state.Snapshot.RealizedPnl
        _simulationCompletedTrades = state.Snapshot.CompletedTrades
        _simulationWinningTrades = state.Snapshot.WinningTrades
        _simulationLosingTrades = state.Snapshot.LosingTrades
        _gridEntryDiagnostics.Clear()
        _gridDiagnosticMinute.Clear()
        For Each item In state.Snapshot.GridEntryDiagnostics
            _gridEntryDiagnostics(item.Key) = item.Value
        Next
        _simulationLastAction = If(String.IsNullOrWhiteSpace(state.Snapshot.LastAction),
                                    "Simulação restaurada",
                                    state.Snapshot.LastAction)
        _riskBrakeState = state.Snapshot.RiskBrakeState
        _bitcoinReversalConfirmed = _riskBrakeState <> SpotBotRiskBrakeState.HardStop
        _bitcoinReversalLowestPrice = 0D
        _bitcoinReversalRecoveryCount = 0
        _bitcoinReversalLastCandleUtc = DateTime.MinValue
        _riskBrakeSessionStartEquity = Math.Max(0D, state.Snapshot.StartingQuote)
        _riskBrakeManualRealizedPnl = state.Snapshot.RiskBrakeManualRealizedPnl
        _riskBrakePeakEquity = Math.Max(
            _riskBrakeSessionStartEquity,
            If(state.Snapshot.RiskBrakePeakEquity > 0D, state.Snapshot.RiskBrakePeakEquity, state.Snapshot.Equity))
        _riskBrakeConsecutiveLosses = Math.Max(0, state.Snapshot.RiskBrakeConsecutiveLosses)
        _riskBrakePauseUntilUtc = state.Snapshot.RiskBrakePauseUntilUtc
        _riskBrakeReason = If(state.Snapshot.RiskBrakeReason, String.Empty)
        _riskBrakeBlockedEntries = Math.Max(0, state.Snapshot.RiskBrakeBlockedEntries)
        _riskBrakeEstimatedAvoidedPnl = Math.Max(0D, state.Snapshot.RiskBrakeEstimatedAvoidedPnl)
        _riskBrakePauseCount = Math.Max(0, state.Snapshot.RiskBrakePauseCount)
        _riskBrakeLastPauseStartedUtc = state.Snapshot.RiskBrakeLastPauseStartedUtc
        _riskBrakeLastPauseEndedUtc = state.Snapshot.RiskBrakeLastPauseEndedUtc
        _riskBrakeBlockedCandidates.Clear()
        _simulationPositions.Clear()
        _gridEmergencyExits.Clear()
        _gridRecoveryEntryPrices.Clear()
        _gridConsecutiveStops.Clear()
        _gridBlockedUntilUtc.Clear()

        If state.GridGuards IsNot Nothing Then
            For Each guard In state.GridGuards
                If guard Is Nothing OrElse String.IsNullOrWhiteSpace(guard.Symbol) Then Continue For
                Dim symbol = NormalizeSymbol(guard.Symbol)
                If guard.RecoveryEntryPrice > 0D Then
                    _gridRecoveryEntryPrices(symbol) = guard.RecoveryEntryPrice
                End If
                If guard.ConsecutiveStops > 0 Then
                    _gridConsecutiveStops(symbol) = guard.ConsecutiveStops
                End If
                If guard.EmergencyExitUtc > DateTime.MinValue Then _gridEmergencyExits(symbol) = guard.EmergencyExitUtc
                If guard.BlockedUntilUtc > DateTime.MinValue Then
                    _gridBlockedUntilUtc(symbol) = guard.BlockedUntilUtc.ToUniversalTime()
                End If
            Next
        End If

        If state.Positions Is Nothing OrElse state.Positions.Count = 0 Then
            _activeRunId = state.RunId
            _restoredStatePending = True
            Return
        End If

        For Each persistedPosition In state.Positions
            If persistedPosition Is Nothing OrElse String.IsNullOrWhiteSpace(persistedPosition.Symbol) OrElse
               persistedPosition.Quantity <= 0D OrElse persistedPosition.EntryPrice <= 0D Then
                Continue For
            End If

            Dim restoredPosition = New SimulationPosition With {
                .Symbol = NormalizeSymbol(persistedPosition.Symbol),
                .Strategy = If(String.IsNullOrWhiteSpace(persistedPosition.Strategy),
                               If(state.EnabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive), "Grid V2", "Desconhecida"),
                               persistedPosition.Strategy),
                .Quantity = persistedPosition.Quantity,
                .EntryPrice = persistedPosition.EntryPrice,
                .CostBasis = persistedPosition.CostBasis,
                .LastPrice = If(persistedPosition.CurrentPrice > 0D, persistedPosition.CurrentPrice, persistedPosition.EntryPrice),
                 .HighestPrice = Math.Max(persistedPosition.HighestPrice,
                                         Math.Max(persistedPosition.CurrentPrice, persistedPosition.EntryPrice)),
                 .SupportPrice = persistedPosition.SupportPrice,
                 .InitialStopPrice = If(persistedPosition.InitialStopPrice > 0D,
                                        persistedPosition.InitialStopPrice,
                                        persistedPosition.StopPrice),
                .StopPrice = persistedPosition.StopPrice,
                .TakeProfitPrice = persistedPosition.TakeProfitPrice,
                 .GridManaged = persistedPosition.GridManaged OrElse
                                (String.IsNullOrWhiteSpace(persistedPosition.Strategy) AndAlso
                                 (state.EnabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
                                  state.EnabledStrategies.Contains(SpotBotStrategyKind.GridRegime))),
                 .GridLevelCount = Math.Max(1, persistedPosition.GridLevelCount),
                 .GridAnchorPrice = If(persistedPosition.GridAnchorPrice > 0D,
                                       persistedPosition.GridAnchorPrice,
                                       persistedPosition.EntryPrice),
                 .LastGridEntryPrice = If(persistedPosition.LastGridEntryPrice > 0D,
                                          persistedPosition.LastGridEntryPrice,
                                          persistedPosition.EntryPrice),
                 .GridSpacingPercent = If(persistedPosition.GridSpacingPercent > 0D,
                                          persistedPosition.GridSpacingPercent,
                                          _configuration.GridV2SpacingMinimumPercent),
                .GridLevels = If(persistedPosition.GridLevels Is Nothing,
                                 New List(Of SpotBotGridLevel)(),
                                 persistedPosition.GridLevels.Select(Function(level) New SpotBotGridLevel With {
                                     .EntryPrice = level.EntryPrice,
                                     .Quantity = level.Quantity,
                                     .CostBasis = level.CostBasis,
                                     .TakeProfitPrice = level.TakeProfitPrice,
                                     .StopPrice = level.StopPrice,
                                     .PartialTargetTaken = level.PartialTargetTaken,
                                     .RegimeReductionTaken = level.RegimeReductionTaken,
                                     .TimeReductionTaken = level.TimeReductionTaken,
                                     .OpenedAtUtc = level.OpenedAtUtc}).ToList()),
                .EntryTimestampUtc = persistedPosition.OpenedAtUtc
            }
            _simulationPositions(NormalizeSymbol(persistedPosition.Symbol)) = restoredPosition
            EnsureGridLevelsLocked(restoredPosition, _configuration)
        Next

        If _simulationPositions.Count = 0 Then
            _activeRunId = state.RunId
            _restoredStatePending = True
            Return
        End If

        _activeRunId = state.RunId
        _restoredStatePending = True
    End Sub

    Private Function GetGridGuardStates() As IReadOnlyList(Of SpotBotGridGuardState)
        SyncLock _sync
            Dim symbols As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            symbols.UnionWith(_gridEmergencyExits.Keys)
            For Each symbol In _gridRecoveryEntryPrices.Keys
                symbols.Add(symbol)
            Next
            For Each symbol In _gridConsecutiveStops.Keys
                symbols.Add(symbol)
            Next
            For Each symbol In _gridBlockedUntilUtc.Keys
                symbols.Add(symbol)
            Next

            Dim guards As New List(Of SpotBotGridGuardState)()
            For Each symbol In symbols.OrderBy(Function(item) item, StringComparer.OrdinalIgnoreCase)
                Dim consecutiveStops = 0
                _gridConsecutiveStops.TryGetValue(symbol, consecutiveStops)
                Dim recoveryEntryPrice = 0D
                _gridRecoveryEntryPrices.TryGetValue(symbol, recoveryEntryPrice)
                Dim blockedUntilUtc = DateTime.MinValue
                _gridBlockedUntilUtc.TryGetValue(symbol, blockedUntilUtc)

                Dim emergencyUtc As DateTime
                _gridEmergencyExits.TryGetValue(symbol, emergencyUtc)
                If emergencyUtc = DateTime.MinValue AndAlso consecutiveStops <= 0 AndAlso recoveryEntryPrice <= 0D AndAlso blockedUntilUtc = DateTime.MinValue Then
                    Continue For
                End If

                guards.Add(New SpotBotGridGuardState With {
                    .Symbol = symbol,
                    .EmergencyExitUtc = emergencyUtc,
                    .ConsecutiveStops = Math.Max(0, consecutiveStops),
                    .RecoveryEntryPrice = Math.Max(0D, recoveryEntryPrice),
                    .BlockedUntilUtc = If(blockedUntilUtc = DateTime.MinValue, DateTime.MinValue, blockedUntilUtc.ToUniversalTime())
                })
            Next
            Return guards
        End SyncLock
    End Function

    Private Function BuildSimulationSnapshotLocked(configuration As SpotBotConfiguration) As SpotBotSimulationSnapshot
        Dim openValue = 0D
        Dim unrealizedPnl = 0D
        Dim estimatedAvoidedPnl = _riskBrakeEstimatedAvoidedPnl +
                                  CurrentRiskBrakeBlockedCandidatesEstimateLocked(configuration)

        For Each position In _simulationPositions.Values
            openValue += position.Quantity * position.LastPrice
            unrealizedPnl += position.Quantity * position.LastPrice - position.CostBasis
        Next

        Dim equity = _simulationQuoteBalance + openValue
        Return New SpotBotSimulationSnapshot With {
            .StartingQuote = configuration.SimulationStartingQuote,
            .QuoteBalance = _simulationQuoteBalance,
            .OpenValue = openValue,
            .RealizedPnl = _simulationRealizedPnl,
            .UnrealizedPnl = unrealizedPnl,
            .Equity = equity,
            .TotalPnl = equity - configuration.SimulationStartingQuote,
            .CompletedTrades = _simulationCompletedTrades,
            .WinningTrades = _simulationWinningTrades,
            .LosingTrades = _simulationLosingTrades,
            .OpenPositions = _simulationPositions.Count,
            .LastAction = _simulationLastAction,
            .GridEntryDiagnostics = New Dictionary(Of String, Long)(_gridEntryDiagnostics, StringComparer.Ordinal),
            .RiskBrakeState = _riskBrakeState,
            .RiskBrakeManualRealizedPnl = _riskBrakeManualRealizedPnl,
            .RiskBrakePeakEquity = _riskBrakePeakEquity,
            .RiskBrakeConsecutiveLosses = _riskBrakeConsecutiveLosses,
            .RiskBrakePauseUntilUtc = _riskBrakePauseUntilUtc,
            .RiskBrakeReason = _riskBrakeReason,
            .RiskBrakeBlockedEntries = _riskBrakeBlockedEntries,
            .RiskBrakeEstimatedAvoidedPnl = estimatedAvoidedPnl,
            .RiskBrakePauseCount = _riskBrakePauseCount,
            .RiskBrakeLastPauseStartedUtc = _riskBrakeLastPauseStartedUtc,
            .RiskBrakeLastPauseEndedUtc = _riskBrakeLastPauseEndedUtc
        }
    End Function

    Public Function GetPriceHistory(symbol As String) As IReadOnlyList(Of SpotBotPricePoint)
        Dim normalizedSymbol = NormalizeSymbol(symbol)
        SyncLock _sync
            Dim history As List(Of SpotBotPricePoint) = Nothing
            If Not _priceHistory.TryGetValue(normalizedSymbol, history) Then
                Return Array.Empty(Of SpotBotPricePoint)()
            End If

            Return history.ToArray()
        End SyncLock
    End Function

    ''' <summary>
    ''' Retorna os trades fechados pelo último processamento de preço. O método
    ''' é usado pelo replay determinístico para não depender da ordem de leitura
    ''' do SQLite durante a execução.
    ''' </summary>
    Public Function GetLastCompletedTrades() As IReadOnlyList(Of SpotBotSimulationTrade)
        SyncLock _sync
            Return _lastCompletedTrades.ToArray()
        End SyncLock
    End Function

    Private Sub ApplyBacktestOptionsLocked(options As SpotBotBacktestOptions)
        If options Is Nothing Then Return

        If options.FeeRateOverridePercent >= 0D Then
            _configuration.SimulationFeeRate = Math.Min(5D, Math.Max(0D, options.FeeRateOverridePercent)) / 100D
        End If
        If options.SlippagePercentOverride >= 0D Then
            _configuration.SimulationSlippagePercent = Math.Min(5D, Math.Max(0D, options.SlippagePercentOverride))
        End If
        _configuration.SimulationSpreadPercent = Math.Min(10D, Math.Max(0D, options.SpreadPercent))
        _configuration.SimulationExecutionDelaySeconds = Math.Max(0, options.ExecutionDelaySeconds)
        _configuration.SimulationDynamicSlippageEnabled = options.DynamicSlippageEnabled
        _configuration.SimulationDynamicSlippageMultiplier = Math.Min(10D, Math.Max(0D, options.DynamicSlippageMultiplier))
        _configuration.SimulationMaximumSlippagePercent = Math.Min(10D, Math.Max(0D, options.MaximumSlippagePercent))
        _configuration.SimulationVolumeParticipationPercent = Math.Min(100D, Math.Max(0D, options.VolumeParticipationPercent))
        _configuration.SimulationOrderRejectionPercent = Math.Min(100D, Math.Max(0D, options.OrderRejectionPercent))
        _configuration.SimulationPartialFillEnabled = options.PartialFillEnabled
        _configuration.SimulationPartialFillProbabilityPercent = Math.Min(100D, Math.Max(0D, options.PartialFillProbabilityPercent))
        _configuration.SimulationMinimumFillPercent = Math.Min(100D, Math.Max(1D, options.MinimumFillPercent))
        _configuration.SimulationExitExecutionDelaySeconds = Math.Max(0, options.ExitExecutionDelaySeconds)
        _configuration.SimulationApplyLatencyToExits = options.ApplyLatencyToExits
        _configuration.SimulationUseExecutionBook = options.UseExecutionBook
        _configuration.SimulationPriceTickSize = Math.Max(0D, options.PriceTickSize)
        _configuration.SimulationQuantityStep = Math.Max(0D, options.QuantityStep)
        _configuration.SimulationMinimumNotional = Math.Max(0D, options.MinimumNotional)
        If options.MakerFeeRatePercent >= 0D Then
            _configuration.SimulationMakerFeeRate = Math.Min(5D, options.MakerFeeRatePercent) / 100D
        End If
        If options.TakerFeeRatePercent >= 0D Then
            _configuration.SimulationTakerFeeRate = Math.Min(5D, options.TakerFeeRatePercent) / 100D
        End If
    End Sub

    Private Function ValidateBacktestDataLocked(
        candles As IReadOnlyList(Of SpotBotBacktestCandle),
        options As SpotBotBacktestOptions,
        ByRef gapCount As Integer) As List(Of String)

        Dim warnings As New List(Of String)()
        gapCount = 0
        If candles Is Nothing OrElse candles.Count = 0 Then Return warnings

        Dim gridEnabled = _configuration.EnabledStrategies.Contains(SpotBotStrategyKind.GridAdaptive) OrElse
                          _configuration.EnabledStrategies.Contains(SpotBotStrategyKind.GridRegime)
        Dim hasOneMinute = candles.Any(Function(item) item.IntervalMinutes = 1)
        If gridEnabled AndAlso options IsNot Nothing AndAlso options.RequireOneMinuteBaseForGrid AndAlso Not hasOneMinute Then
            Throw New InvalidOperationException(
                "O Grid V2 exige candles de 1 minuto no backtest. " &
                "Não é seguro transformar candles maiores em precisão de 1m.")
        End If

        Dim tolerance = Math.Max(1, If(options Is Nothing, 3, options.GapToleranceIntervals))
        For Each group In candles.
            GroupBy(Function(item) $"{item.Symbol}|{item.IntervalMinutes}", StringComparer.OrdinalIgnoreCase)
            Dim ordered = group.OrderBy(Function(item) item.TimestampUtc).ToList()
            Dim expected = TimeSpan.FromMinutes(Math.Max(1, group.First().IntervalMinutes))
            For index = 1 To ordered.Count - 1
                Dim delta = ordered(index).TimestampUtc - ordered(index - 1).TimestampUtc
                If delta > TimeSpan.FromTicks(expected.Ticks * tolerance) Then
                    gapCount += 1
                    If warnings.Count < 10 Then
                        warnings.Add(
                            $"Gap detectado em {group.First().Symbol} {group.First().IntervalMinutes}m: " &
                            $"{ordered(index - 1).TimestampUtc:yyyy-MM-dd HH:mm} → " &
                            $"{ordered(index).TimestampUtc:yyyy-MM-dd HH:mm} ({delta.TotalMinutes:0.#} min).")
                    End If
                End If
            Next
        Next

        If gapCount > 10 Then
            warnings.Add($"Mais {gapCount - 10} gap(s) não exibido(s) no log.")
        End If
        Return warnings
    End Function

    ''' <summary>
    ''' Reproduz candles históricos em ordem temporal fixa, expandindo cada
    ''' OHLCV em pontos intrabar. O caminho usado é explícito para que um candle
    ''' que toque stop e alvo não produza um resultado aleatório.
    ''' </summary>
    Public Function RunDeterministicBacktest(
        candles As IEnumerable(Of SpotBotBacktestCandle),
        Optional options As SpotBotBacktestOptions = Nothing) As SpotBotBacktestResult

        If _persistRuns AndAlso Not _isBacktest Then
            Throw New InvalidOperationException("Use um motor exclusivo para executar o backtest.")
        End If
        If candles Is Nothing Then Throw New ArgumentNullException(NameOf(candles))
        Dim runOptions = If(options, New SpotBotBacktestOptions())
        Dim normalizedCandles As New List(Of SpotBotBacktestCandle)()

        For Each source In candles
            If source Is Nothing Then Continue For
            Dim symbol = NormalizeSymbol(source.Symbol)
            If String.IsNullOrWhiteSpace(symbol) Then
                Throw New ArgumentException("Cada candle do backtest precisa de um símbolo.", NameOf(candles))
            End If

            Dim timestamp = If(
                source.TimestampUtc.Kind = DateTimeKind.Unspecified,
                DateTime.SpecifyKind(source.TimestampUtc, DateTimeKind.Utc),
                source.TimestampUtc.ToUniversalTime())
            Dim intervalMinutes = Math.Max(1, source.IntervalMinutes)
            If Not source.IsClosed OrElse timestamp = DateTime.MinValue OrElse
               source.Open <= 0D OrElse source.High <= 0D OrElse
               source.Low <= 0D OrElse source.Close <= 0D OrElse
               source.Volume < 0D Then
                Throw New ArgumentException(
                    $"Candle inválido em {symbol} {timestamp:O}: OHLCV precisa estar preenchido e fechado.",
                    NameOf(candles))
            End If

            If source.High < Math.Max(source.Open, source.Close) OrElse
               source.Low > Math.Min(source.Open, source.Close) OrElse
               source.High < source.Low Then
                Throw New ArgumentException(
                    $"Candle inválido em {symbol} {timestamp:O}: máxima/mínima incompatível com OHLC.",
                    NameOf(candles))
            End If

            If source.BidPrice < 0D OrElse source.AskPrice < 0D OrElse
               source.BidDepthQuote < 0D OrElse source.AskDepthQuote < 0D OrElse
               source.PriceTickSize < 0D OrElse source.QuantityStep < 0D OrElse
               source.MinimumNotional < 0D OrElse source.MakerFeeRate < 0D OrElse
               source.TakerFeeRate < 0D Then
                Throw New ArgumentException(
                    $"Candle inválido em {symbol} {timestamp:O}: campos de microestrutura não podem ser negativos.",
                    NameOf(candles))
            End If
            If source.BidPrice > 0D AndAlso source.AskPrice > 0D AndAlso source.BidPrice > source.AskPrice Then
                Throw New ArgumentException(
                    $"Candle inválido em {symbol} {timestamp:O}: bid maior que ask.",
                    NameOf(candles))
            End If

            normalizedCandles.Add(New SpotBotBacktestCandle With {
                .Symbol = symbol,
                .TimestampUtc = timestamp,
                .IntervalMinutes = intervalMinutes,
                .Open = source.Open,
                .High = source.High,
                .Low = source.Low,
                .Close = source.Close,
                .Volume = source.Volume,
                .BidPrice = source.BidPrice,
                .AskPrice = source.AskPrice,
                .BidDepthQuote = source.BidDepthQuote,
                .AskDepthQuote = source.AskDepthQuote,
                .PriceTickSize = source.PriceTickSize,
                .QuantityStep = source.QuantityStep,
                .MinimumNotional = source.MinimumNotional,
                .MakerFeeRate = source.MakerFeeRate,
                .TakerFeeRate = source.TakerFeeRate,
                .IsClosed = True})
        Next

        If normalizedCandles.Count = 0 Then
            Throw New ArgumentException("O backtest precisa de pelo menos um candle fechado.", NameOf(candles))
        End If

        normalizedCandles = normalizedCandles.
            OrderBy(Function(item) item.TimestampUtc).
            ThenBy(Function(item) item.Symbol, StringComparer.OrdinalIgnoreCase).
            ThenBy(Function(item) item.IntervalMinutes).
            ToList()

        Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each candle In normalizedCandles
            Dim key = $"{candle.Symbol}|{candle.IntervalMinutes}|{candle.TimestampUtc.Ticks}"
            If Not seen.Add(key) Then
                Throw New ArgumentException(
                    $"Candle duplicado no backtest: {candle.Symbol} {candle.TimestampUtc:O} ({candle.IntervalMinutes}m).",
                    NameOf(candles))
            End If
        Next

        If runOptions.ResetBeforeRun Then
            If IsRunning Then [Stop]()
            ResetHistory()
        End If

        Dim validationWarnings As New List(Of String)()
        Dim gapCount As Integer
        SyncLock _sync
            _configuration.SimulationOnly = True
            If _configuration.EnabledStrategies.Count = 0 Then
                Throw New InvalidOperationException("Selecione pelo menos uma estratégia antes do backtest.")
            End If
            ApplyBacktestOptionsLocked(runOptions)
            validationWarnings = ValidateBacktestDataLocked(normalizedCandles, runOptions, gapCount)
        End SyncLock

        ' O replay possui sua própria fonte histórica e não depende do
        ' WebSocket público usado pelo paper trading.
        SetMarketDataAvailability(True)
        If Not IsRunning Then Start()

        Dim result As New SpotBotBacktestResult With {
            .RunId = ActiveRunId,
            .PathMode = runOptions.PathMode,
            .ScenarioName = If(String.IsNullOrWhiteSpace(runOptions.ScenarioName), "Base", runOptions.ScenarioName),
            .FirstTimestampUtc = normalizedCandles(0).TimestampUtc,
            .LastTimestampUtc = normalizedCandles(normalizedCandles.Count - 1).TimestampUtc,
            .EffectiveFeeRatePercent = _configuration.SimulationFeeRate * 100D,
            .EffectiveSlippagePercent = _configuration.SimulationSlippagePercent,
            .SpreadPercent = _configuration.SimulationSpreadPercent,
            .ExecutionDelaySeconds = _configuration.SimulationExecutionDelaySeconds,
            .ExitExecutionDelaySeconds = _configuration.SimulationExitExecutionDelaySeconds,
            .ApplyLatencyToExits = _configuration.SimulationApplyLatencyToExits,
            .VolumeParticipationPercent = _configuration.SimulationVolumeParticipationPercent,
            .OrderRejectionPercent = _configuration.SimulationOrderRejectionPercent,
            .PartialFillEnabled = _configuration.SimulationPartialFillEnabled,
            .PartialFillProbabilityPercent = _configuration.SimulationPartialFillProbabilityPercent,
            .MinimumFillPercent = _configuration.SimulationMinimumFillPercent,
            .GapCount = gapCount}
        result.ValidationWarnings.AddRange(validationWarnings)

        Try
            Dim candlesWithBook As New HashSet(Of SpotBotBacktestCandle)()
            _useRecordedGridStops = runOptions.ReadGridStopTrades IsNot Nothing
            result.AggregateStopReplayEnabled = _useRecordedGridStops
            Dim trades As New PriorityQueue(Of (Candle As SpotBotBacktestCandle, Tick As SpotBotPricePoint), (Time As DateTime, Sequence As Long))
            Dim scheduled As New HashSet(Of SpotBotBacktestCandle)()
            Dim sequence As Long
            ' No modo fechamento precisamos também de uma visita à abertura para agendar os negócios.
            Dim closeOnly = _useRecordedGridStops AndAlso runOptions.PathMode = SpotBotBacktestPathMode.CloseOnly
            Dim clockMode = If(closeOnly, SpotBotBacktestPathMode.OpenLowHighClose, runOptions.PathMode)
            For Each replay In EnumerateBacktestPricePoints(normalizedCandles, clockMode)
                Dim candle = replay.Candle
                Dim point = replay.Point
                While trades.Count > 0 AndAlso trades.Peek().Tick.TimestampUtc < point.TimestampUtc
                    Dim item = trades.Dequeue()
                    ProcessRecordedGridTick(item.Candle, item.Tick, runOptions, result, candlesWithBook)
                End While
                If Not closeOnly OrElse replay.IsClose Then
                    Dim capturedBook = If(runOptions.UseExecutionBook,
                                          runOptions.ExecutionBookReplay?.FindSnapshot(candle.Symbol, point.TimestampUtc), Nothing)
                    Dim book = CreateExecutionSnapshot(candle, capturedBook)
                    If runOptions.UseExecutionBook AndAlso book.HasBook Then candlesWithBook.Add(candle)
                    ProcessPrice(
                        candle.Symbol,
                        point.Price,
                        point.TimestampUtc,
                        quoteVolume24h:=candle.Volume / If(closeOnly, 1, replay.PathCount),
                        candleVolume:=If(replay.IsClose, candle.Volume, 0D),
                        executionSnapshot:=book)
                    result.PricePointsProcessed += 1
                    result.Trades.AddRange(GetLastCompletedTrades())

                End If
                If _useRecordedGridStops AndAlso Not scheduled.Contains(candle) AndAlso Not replay.IsClose Then
                    Dim position As SimulationPosition = Nothing
                    If _simulationPositions.TryGetValue(candle.Symbol, position) AndAlso position.GridManaged Then
                        scheduled.Add(candle)
                        For Each tick In runOptions.ReadGridStopTrades.Invoke(candle.Symbol, candle.TimestampUtc)
                            If tick.TimestampUtc < point.TimestampUtc Then Continue For
                            trades.Enqueue((candle, tick), (tick.TimestampUtc, sequence))
                            sequence += 1
                        Next
                    End If
                End If
                If Not replay.IsClose Then Continue For
                scheduled.Remove(candle)
                If candlesWithBook.Remove(candle) Then result.ExecutionBookCandles += 1
                If IsBitcoinSymbol(candle.Symbol) Then
                    If candle.IntervalMinutes = 1 Then
                        ProcessBitcoinCandle("1m", candle.TimestampUtc, candle.Open, candle.High,
                                             candle.Low, candle.Close, candle.Volume, True, point.TimestampUtc)
                    ElseIf candle.IntervalMinutes >= 1440 Then
                        ProcessBitcoinCandle("1d", candle.TimestampUtc, candle.Open, candle.High,
                                             candle.Low, candle.Close, candle.Volume, True, point.TimestampUtc)
                        TryAutoResumeAfterBitcoinRecovery(point.TimestampUtc)
                    End If
                End If
                result.CandlesProcessed += 1
            Next

            result.Snapshot = GetSimulationSnapshot()
            result.OpenPositions = GetOpenPositions().ToList()
            SyncLock _sync
                result.PendingEntries = _backtestPendingEntries.Count
                result.PendingExits = _backtestPendingExits.Count
                result.RequestedOrders = _simulationRequestedOrders
                result.FilledOrders = _simulationFilledOrders
                result.RejectedOrders = _simulationRejectedOrders
                result.PartialFills = _simulationPartialFills
            End SyncLock
            Return result
        Finally
            _useRecordedGridStops = False
            If runOptions.StopAtEnd AndAlso IsRunning Then [Stop]()
        End Try
    End Function

    Private Sub ProcessRecordedGridTick(candle As SpotBotBacktestCandle, tick As SpotBotPricePoint,
                                        options As SpotBotBacktestOptions, result As SpotBotBacktestResult,
                                        candlesWithBook As HashSet(Of SpotBotBacktestCandle))
        Dim position As SimulationPosition = Nothing
        If Not _simulationPositions.TryGetValue(candle.Symbol, position) OrElse Not position.GridManaged Then Return
        Dim completed As New List(Of SpotBotSimulationTrade)()
        Dim book = If(options.UseExecutionBook, options.ExecutionBookReplay?.FindSnapshot(candle.Symbol, tick.TimestampUtc), Nothing)
        Dim execution = CreateExecutionSnapshot(candle, book)
        ' O bid/ask embutido em OHLCV não tem horário intraminuto conhecido.
        If book Is Nothing Then
            execution.BidPrice = 0D
            execution.AskPrice = 0D
            execution.BidDepthQuote = 0D
            execution.AskDepthQuote = 0D
        Else
            candlesWithBook.Add(candle)
        End If
        result.AggregateStopTicks += 1
        SyncLock _sync
            _activeExecutionSnapshot = execution
            _activeCandleVolume = tick.Volume
            Try
                Dim history = GetOrCreateRsiCandleHistory(candle.Symbol)
                position.LastPrice = tick.Price
                position.HighestPrice = Math.Max(position.HighestPrice, tick.Price)
                Dim pending As PendingBacktestExit = Nothing
                If _backtestPendingExits.TryGetValue(candle.Symbol, pending) Then
                    If pending.GridLevelEntryPrice > 0D AndAlso pending.Observation IsNot Nothing Then
                        ProcessPendingBacktestExitsLocked(candle.Symbol, tick.Price, tick.TimestampUtc, _configuration, completed, history)
                    End If
                Else
                    UpdateDynamicStop(position, tick.Price, _configuration, history)
                    CloseReachedGridStopsLocked(candle.Symbol, tick.Price, tick.TimestampUtc, position, _configuration, history, completed)
                End If
            Finally
                _activeExecutionSnapshot = Nothing
                _activeCandleVolume = 0D
            End Try
        End SyncLock
        result.Trades.AddRange(completed)
        If ActiveRunId > 0 Then
            For Each trade In completed
                SpotTradeBotRepository.SaveTrade(ActiveRunId, trade)
            Next
        End If
    End Sub

    Private Shared Iterator Function EnumerateBacktestPricePoints(
        candles As IReadOnlyList(Of SpotBotBacktestCandle),
        pathMode As SpotBotBacktestPathMode) As IEnumerable(Of (Candle As SpotBotBacktestCandle, Point As BacktestPricePoint, PathCount As Integer, IsClose As Boolean))

        Dim pending As New PriorityQueue(Of (Candle As SpotBotBacktestCandle, Point As BacktestPricePoint, PathCount As Integer, IsClose As Boolean),
                                         (Timestamp As DateTime, Sequence As Long))()
        Dim sequence As Long = 0
        For Each candle In candles
            ' Candles são ordenados pela abertura. Pontos anteriores à próxima
            ' abertura já podem sair sem inverter o relógio entre símbolos.
            While pending.Count > 0 AndAlso pending.Peek().Point.TimestampUtc <= candle.TimestampUtc
                Yield pending.Dequeue()
            End While
            Dim path = BuildBacktestPricePath(candle, pathMode)
            For index = 0 To path.Count - 1
                Dim point = path(index)
                pending.Enqueue((candle, point, path.Count, index = path.Count - 1), (point.TimestampUtc, sequence))
                sequence += 1
            Next
        Next
        While pending.Count > 0
            Yield pending.Dequeue()
        End While
    End Function

    Private Shared Function BuildBacktestPricePath(
        candle As SpotBotBacktestCandle,
        pathMode As SpotBotBacktestPathMode) As List(Of BacktestPricePoint)

        Dim intervalTicks = TimeSpan.FromMinutes(Math.Max(1, candle.IntervalMinutes)).Ticks
        Dim firstOffset = Math.Max(1L, intervalTicks \ 4L)
        Dim secondOffset = Math.Max(firstOffset + 1L, intervalTicks \ 2L)
        Dim closeOffset = Math.Max(secondOffset + 1L, intervalTicks - 1L)
        Dim openPoint = New BacktestPricePoint(candle.TimestampUtc, candle.Open)
        Dim firstPoint = New BacktestPricePoint(candle.TimestampUtc.AddTicks(firstOffset), candle.Low)
        Dim secondPoint = New BacktestPricePoint(candle.TimestampUtc.AddTicks(secondOffset), candle.High)
        Dim closePoint = New BacktestPricePoint(candle.TimestampUtc.AddTicks(closeOffset), candle.Close)

        Select Case pathMode
            Case SpotBotBacktestPathMode.OpenHighLowClose
                Return New List(Of BacktestPricePoint) From {
                    openPoint,
                    New BacktestPricePoint(firstPoint.TimestampUtc, candle.High),
                    New BacktestPricePoint(secondPoint.TimestampUtc, candle.Low),
                    closePoint}
            Case SpotBotBacktestPathMode.CloseOnly
                Return New List(Of BacktestPricePoint) From {closePoint}
            Case Else
                ' ConservativeLong e OpenLowHighClose usam a mínima antes da máxima.
                Return New List(Of BacktestPricePoint) From {
                    openPoint,
                    firstPoint,
                    secondPoint,
                    closePoint}
        End Select
    End Function

    Private Function CreateExecutionSnapshot(
        candle As SpotBotBacktestCandle,
        capturedBook As SpotBotExecutionSnapshot) As SpotBotExecutionSnapshot

        Return New SpotBotExecutionSnapshot With {
            .CapturedAtUtc = If(capturedBook Is Nothing, DateTime.MinValue, capturedBook.CapturedAtUtc),
            .BidPrice = If(capturedBook Is Nothing, candle.BidPrice, capturedBook.BidPrice),
            .AskPrice = If(capturedBook Is Nothing, candle.AskPrice, capturedBook.AskPrice),
            .BidDepthQuote = If(capturedBook Is Nothing, candle.BidDepthQuote, capturedBook.BidDepthQuote),
            .AskDepthQuote = If(capturedBook Is Nothing, candle.AskDepthQuote, capturedBook.AskDepthQuote),
            .PriceTickSize = If(candle.PriceTickSize > 0D, candle.PriceTickSize, _configuration.SimulationPriceTickSize),
            .QuantityStep = If(candle.QuantityStep > 0D, candle.QuantityStep, _configuration.SimulationQuantityStep),
            .MinimumNotional = If(candle.MinimumNotional > 0D, candle.MinimumNotional, _configuration.SimulationMinimumNotional),
            .MakerFeeRate = candle.MakerFeeRate,
            .TakerFeeRate = candle.TakerFeeRate}
    End Function

    Private Shared Function IsBitcoinSymbol(symbol As String) As Boolean
        Dim normalized = NormalizeSymbol(symbol).Replace("/", String.Empty).Replace("-", String.Empty)
        Return normalized = "BTC" OrElse normalized.StartsWith("BTCUSDT", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Function GetOrCreateRsiCandleHistory(symbol As String) As List(Of SpotBotPricePoint)
        Dim history As List(Of SpotBotPricePoint) = Nothing
        If Not _rsiCandleHistory.TryGetValue(symbol, history) Then
            history = New List(Of SpotBotPricePoint)()
            _rsiCandleHistory(symbol) = history
        End If

        Return history
    End Function

    Private Function GetOrCreateBollingerCandleHistory(symbol As String) As List(Of SpotBotPricePoint)
        Dim history As List(Of SpotBotPricePoint) = Nothing
        If Not _bollingerCandleHistory.TryGetValue(symbol, history) Then
            history = New List(Of SpotBotPricePoint)()
            _bollingerCandleHistory(symbol) = history
        End If

        Return history
    End Function

    Private Function GetOrCreateWaveCandleHistory(symbol As String) As List(Of SpotBotPricePoint)
        Dim history As List(Of SpotBotPricePoint) = Nothing
        If Not _waveCandleHistory.TryGetValue(symbol, history) Then
            history = New List(Of SpotBotPricePoint)()
            _waveCandleHistory(symbol) = history
        End If

        Return history
    End Function

    Private Function GetOrCreateValueZoneCandleHistory(symbol As String, intervalMinutes As Integer) As List(Of SpotBotPricePoint)
        Dim history As List(Of SpotBotPricePoint) = Nothing
        Dim target = If(intervalMinutes = 2, _valueZoneM2CandleHistory, _valueZoneM5CandleHistory)
        If Not target.TryGetValue(symbol, history) Then
            history = New List(Of SpotBotPricePoint)()
            target(symbol) = history
        End If

        Return history
    End Function

    Private Function GetOrCreateGridTimeframeCandleHistory(symbol As String, intervalMinutes As Integer) As List(Of SpotBotPricePoint)
        Dim history As List(Of SpotBotPricePoint) = Nothing
        Dim target = If(intervalMinutes = 15, _gridRegimeM15CandleHistory, _gridMacroH1CandleHistory)
        If Not target.TryGetValue(symbol, history) Then
            history = New List(Of SpotBotPricePoint)()
            target(symbol) = history
        End If
        Return history
    End Function

    Private Function UpdateGridTimeframeCandle(
        symbol As String,
        timestampUtc As DateTime,
        price As Decimal,
        history As List(Of SpotBotPricePoint),
        ByRef closedCandle As SpotBotPricePoint,
        intervalMinutes As Integer,
        Optional volume As Decimal = 0D) As Boolean

        Dim candleStart = TruncateToFixedInterval(timestampUtc, intervalMinutes)
        Dim currentCandle As CandleState = Nothing
        Dim currentTarget = If(intervalMinutes = 15, _gridRegimeM15CurrentCandles, _gridMacroH1CurrentCandles)

        If Not currentTarget.TryGetValue(symbol, currentCandle) Then
            currentTarget(symbol) = New CandleState With {
                .StartUtc = candleStart,
                .Open = price,
                .High = price,
                .Low = price,
                .Close = price,
                .Volume = Math.Max(0D, volume)}
            Return False
        End If

        If candleStart < currentCandle.StartUtc Then Return False

        If candleStart = currentCandle.StartUtc Then
            currentCandle.High = Math.Max(currentCandle.High, price)
            currentCandle.Low = Math.Min(currentCandle.Low, price)
            currentCandle.Close = price
            currentCandle.Volume += Math.Max(0D, volume)
            Return False
        End If

        closedCandle = New SpotBotPricePoint(
            currentCandle.StartUtc,
            currentCandle.Close,
            currentCandle.Open,
            currentCandle.High,
            currentCandle.Low,
            currentCandle.Volume)
        history.Add(closedCandle)
        Dim maximumCandles = Math.Max(60, _configuration.MaximumPriceHistory)
        If history.Count > maximumCandles Then
            history.RemoveRange(0, history.Count - maximumCandles)
        End If

        currentTarget(symbol) = New CandleState With {
            .StartUtc = candleStart,
            .Open = price,
            .High = price,
            .Low = price,
            .Close = price,
            .Volume = Math.Max(0D, volume)}
        Return True
    End Function

    Private Function UpdateValueZoneCandle(
        symbol As String,
        timestampUtc As DateTime,
        price As Decimal,
        history As List(Of SpotBotPricePoint),
        ByRef closedCandle As SpotBotPricePoint,
        intervalMinutes As Integer,
        Optional volume As Decimal = 0D) As Boolean

        Dim candleStart = TruncateToFixedInterval(timestampUtc, intervalMinutes)
        Dim currentCandle As CandleState = Nothing
        Dim currentTarget = If(intervalMinutes = 2, _valueZoneM2CurrentCandles, _valueZoneM5CurrentCandles)

        If Not currentTarget.TryGetValue(symbol, currentCandle) Then
            currentTarget(symbol) = New CandleState With {
                .StartUtc = candleStart,
                .Open = price,
                .High = price,
                .Low = price,
                .Close = price,
                .Volume = Math.Max(0D, volume)}
            Return False
        End If

        If candleStart < currentCandle.StartUtc Then Return False

        If candleStart = currentCandle.StartUtc Then
            currentCandle.High = Math.Max(currentCandle.High, price)
            currentCandle.Low = Math.Min(currentCandle.Low, price)
            currentCandle.Close = price
            currentCandle.Volume += Math.Max(0D, volume)
            Return False
        End If

        closedCandle = New SpotBotPricePoint(
            currentCandle.StartUtc,
            currentCandle.Close,
            currentCandle.Open,
            currentCandle.High,
            currentCandle.Low,
            currentCandle.Volume)
        history.Add(closedCandle)
        Dim maximumCandles = Math.Max(60, _configuration.MaximumPriceHistory)
        If history.Count > maximumCandles Then
            history.RemoveRange(0, history.Count - maximumCandles)
        End If

        currentTarget(symbol) = New CandleState With {
            .StartUtc = candleStart,
            .Open = price,
            .High = price,
            .Low = price,
            .Close = price,
            .Volume = Math.Max(0D, volume)}
        Return True
    End Function

    Private Function UpdateRsiCandle(
        symbol As String,
        timestampUtc As DateTime,
        price As Decimal,
        history As List(Of SpotBotPricePoint),
        ByRef closedCandle As SpotBotPricePoint,
        Optional volume As Decimal = 0D) As Boolean

        Dim candleStart = TruncateToMinute(timestampUtc)
        Dim currentCandle As RsiCandleState = Nothing

        If Not _rsiCurrentCandles.TryGetValue(symbol, currentCandle) Then
            currentCandle = New RsiCandleState With {
                .StartUtc = candleStart,
                .Open = price,
                .High = price,
                .Low = price,
                .Close = price,
                .Volume = Math.Max(0D, volume)
            }
            _rsiCurrentCandles(symbol) = currentCandle
            Return False
        End If

        If candleStart < currentCandle.StartUtc Then
            Return False
        End If

        If candleStart = currentCandle.StartUtc Then
            currentCandle.High = Math.Max(currentCandle.High, price)
            currentCandle.Low = Math.Min(currentCandle.Low, price)
            currentCandle.Close = price
            currentCandle.Volume += Math.Max(0D, volume)
            Return False
        End If

        closedCandle = New SpotBotPricePoint(
            currentCandle.StartUtc,
            currentCandle.Close,
            currentCandle.Open,
            currentCandle.High,
            currentCandle.Low,
            currentCandle.Volume)
        history.Add(closedCandle)
        Dim maximumCandles = Math.Max(30, _configuration.MaximumPriceHistory)
        If history.Count > maximumCandles Then
            history.RemoveRange(0, history.Count - maximumCandles)
        End If

        _rsiCurrentCandles(symbol) = New RsiCandleState With {
            .StartUtc = candleStart,
            .Open = price,
            .High = price,
            .Low = price,
            .Close = price,
            .Volume = Math.Max(0D, volume)
        }
        Return True
    End Function

    Private Function UpdateBollingerCandle(
        symbol As String,
        timestampUtc As DateTime,
        price As Decimal,
        history As List(Of SpotBotPricePoint),
        ByRef closedCandle As SpotBotPricePoint,
        Optional volume As Decimal = 0D) As Boolean

        Dim candleStart = TruncateToBollingerInterval(timestampUtc, _configuration.BollingerCandleMinutes)
        Dim currentCandle As CandleState = Nothing

        If Not _bollingerCurrentCandles.TryGetValue(symbol, currentCandle) Then
            _bollingerCurrentCandles(symbol) = New CandleState With {
                .StartUtc = candleStart,
                .Open = price,
                .High = price,
                .Low = price,
                .Close = price,
                .Volume = Math.Max(0D, volume)
            }
            Return False
        End If

        If candleStart < currentCandle.StartUtc Then Return False

        If candleStart = currentCandle.StartUtc Then
            currentCandle.High = Math.Max(currentCandle.High, price)
            currentCandle.Low = Math.Min(currentCandle.Low, price)
            currentCandle.Close = price
            currentCandle.Volume += Math.Max(0D, volume)
            Return False
        End If

        closedCandle = New SpotBotPricePoint(
            currentCandle.StartUtc,
            currentCandle.Close,
            currentCandle.Open,
            currentCandle.High,
            currentCandle.Low,
            currentCandle.Volume)
        history.Add(closedCandle)

        Dim maximumCandles = Math.Max(30, _configuration.MaximumPriceHistory)
        If history.Count > maximumCandles Then
            history.RemoveRange(0, history.Count - maximumCandles)
        End If

        _bollingerCurrentCandles(symbol) = New CandleState With {
            .StartUtc = candleStart,
            .Open = price,
            .High = price,
            .Low = price,
            .Close = price,
            .Volume = Math.Max(0D, volume)
        }
        Return True
    End Function

    Private Function UpdateWaveCandle(
        symbol As String,
        timestampUtc As DateTime,
        price As Decimal,
        history As List(Of SpotBotPricePoint),
        ByRef closedCandle As SpotBotPricePoint,
        candleMinutes As Integer,
        Optional volume As Decimal = 0D) As Boolean

        Dim candleStart = TruncateToBollingerInterval(timestampUtc, candleMinutes)
        Dim currentCandle As CandleState = Nothing

        If Not _waveCurrentCandles.TryGetValue(symbol, currentCandle) Then
            _waveCurrentCandles(symbol) = New CandleState With {
                .StartUtc = candleStart,
                .Open = price,
                .High = price,
                .Low = price,
                .Close = price,
                .Volume = Math.Max(0D, volume)}
            Return False
        End If

        If candleStart < currentCandle.StartUtc Then Return False

        If candleStart = currentCandle.StartUtc Then
            currentCandle.High = Math.Max(currentCandle.High, price)
            currentCandle.Low = Math.Min(currentCandle.Low, price)
            currentCandle.Close = price
            currentCandle.Volume += Math.Max(0D, volume)
            Return False
        End If

        closedCandle = New SpotBotPricePoint(
            currentCandle.StartUtc,
            currentCandle.Close,
            currentCandle.Open,
            currentCandle.High,
            currentCandle.Low,
            currentCandle.Volume)
        history.Add(closedCandle)

        Dim maximumCandles = Math.Max(60, _configuration.MaximumPriceHistory)
        If history.Count > maximumCandles Then
            history.RemoveRange(0, history.Count - maximumCandles)
        End If

        _waveCurrentCandles(symbol) = New CandleState With {
            .StartUtc = candleStart,
            .Open = price,
            .High = price,
            .Low = price,
            .Close = price,
            .Volume = Math.Max(0D, volume)}
        Return True
    End Function

    Private Shared Function TruncateToMinute(timestampUtc As DateTime) As DateTime
        Return New DateTime(
            timestampUtc.Year,
            timestampUtc.Month,
            timestampUtc.Day,
            timestampUtc.Hour,
            timestampUtc.Minute,
            0,
            DateTimeKind.Utc)
    End Function

    Private Shared Function TruncateToFixedInterval(timestampUtc As DateTime, intervalMinutes As Integer) As DateTime
        Dim interval = Math.Max(1, intervalMinutes)
        Dim dayStart = New DateTime(
            timestampUtc.Year,
            timestampUtc.Month,
            timestampUtc.Day,
            0,
            0,
            0,
            DateTimeKind.Utc)
        Dim minutesSinceMidnight = timestampUtc.Hour * 60 + timestampUtc.Minute
        Dim bucketMinutes = (minutesSinceMidnight \ interval) * interval
        Return dayStart.AddMinutes(bucketMinutes)
    End Function

    Private Shared Function TruncateToBollingerInterval(timestampUtc As DateTime, intervalMinutes As Integer) As DateTime
        Dim interval = If(intervalMinutes = 240, 240, 1440)
        Dim dayStart = New DateTime(
            timestampUtc.Year,
            timestampUtc.Month,
            timestampUtc.Day,
            0,
            0,
            0,
            DateTimeKind.Utc)

        If interval >= 1440 Then Return dayStart

        Dim minutesSinceMidnight = timestampUtc.Hour * 60 + timestampUtc.Minute
        Dim bucketMinutes = (minutesSinceMidnight \ interval) * interval
        Return dayStart.AddMinutes(bucketMinutes)
    End Function

    Public Function GetSimulationSnapshot() As SpotBotSimulationSnapshot
        SyncLock _sync
            Return BuildSimulationSnapshotLocked(_configuration)
        End SyncLock
    End Function

    Public Function ClosePositionManually(
        symbol As String,
        Optional timestampUtc As DateTime = Nothing) As Boolean

        Dim normalizedSymbol = NormalizeSymbol(symbol)
        If String.IsNullOrWhiteSpace(normalizedSymbol) Then Return False

        Dim completedTrades As New List(Of SpotBotSimulationTrade)()
        Dim snapshot As SpotBotSimulationSnapshot = Nothing
        Dim runId As Long
        Dim closeAt = If(timestampUtc = DateTime.MinValue, DateTime.UtcNow, timestampUtc.ToUniversalTime())

        SyncLock _sync
            Dim position As SimulationPosition = Nothing
            If Not _simulationPositions.TryGetValue(normalizedSymbol, position) OrElse
               position Is Nothing OrElse position.Quantity <= 0D Then
                Return False
            End If

            Dim closePrice = If(position.LastPrice > 0D, position.LastPrice, position.EntryPrice)
            CloseSimulationPosition(
                normalizedSymbol,
                closePrice,
                closeAt,
                position,
                _configuration,
                "MANUAL",
                completedTrades)
            snapshot = BuildSimulationSnapshotLocked(_configuration)
            runId = _activeRunId
        End SyncLock

        If completedTrades.Count = 0 Then Return False

        If runId > 0 Then
            Try
                For Each completedTrade In completedTrades
                    SpotTradeBotRepository.SaveTrade(runId, completedTrade)
                Next
                SpotTradeBotRepository.UpdateRun(
                    runId,
                    snapshot,
                    If(IsRunning, "RUNNING", "STOPPED"))
                SpotTradeBotRepository.SaveOpenPositions(runId, GetOpenPositions())
                SpotTradeBotRepository.SaveGridGuards(runId, GetGridGuardStates())
            Catch ex As Exception
                Debug.WriteLine("Erro salvando fechamento manual da simulação: " & ex.Message)
            End Try
        End If

        RaiseEvent SimulationUpdated(Me, New SpotBotSimulationEventArgs(snapshot))
        Return True
    End Function

    Public Function GetOpenPositions() As IReadOnlyList(Of SpotBotOpenPosition)
        SyncLock _sync
            Return _simulationPositions.Values.
                Select(Function(position)
                           Dim notional = position.Quantity * position.LastPrice
                           Dim unrealizedPnl = notional - position.CostBasis
                           Return New SpotBotOpenPosition With {
                               .Symbol = position.Symbol,
                               .Strategy = position.Strategy,
                               .Side = "LONG",
                               .Quantity = position.Quantity,
                               .EntryPrice = position.EntryPrice,
                               .CurrentPrice = position.LastPrice,
                               .CostBasis = position.CostBasis,
                               .Notional = notional,
                               .UnrealizedPnl = unrealizedPnl,
                               .RoiPercent = If(position.CostBasis = 0D, 0D, unrealizedPnl / position.CostBasis * 100D),
                                .SupportPrice = position.SupportPrice,
                                .InitialStopPrice = position.InitialStopPrice,
                                .StopPrice = position.StopPrice,
                                .TakeProfitPrice = position.TakeProfitPrice,
                                .HighestPrice = position.HighestPrice,
                                .GridManaged = position.GridManaged,
                               .GridLevelCount = Math.Max(0, position.GridLevelCount),
                                .GridAnchorPrice = position.GridAnchorPrice,
                                .LastGridEntryPrice = position.LastGridEntryPrice,
                                .GridSpacingPercent = position.GridSpacingPercent,
                               .GridLevels = If(position.GridLevels Is Nothing,
                                                New List(Of SpotBotGridLevel)(),
                                                position.GridLevels.Select(Function(level) New SpotBotGridLevel With {
                                                    .EntryPrice = level.EntryPrice,
                                                    .Quantity = level.Quantity,
                                                    .CostBasis = level.CostBasis,
                                                    .TakeProfitPrice = level.TakeProfitPrice,
                                                    .StopPrice = level.StopPrice,
                                                    .PartialTargetTaken = level.PartialTargetTaken,
                                                    .RegimeReductionTaken = level.RegimeReductionTaken,
                                                    .TimeReductionTaken = level.TimeReductionTaken,
                                                    .OpenedAtUtc = level.OpenedAtUtc}).ToList()),
                               .OpenedAtUtc = position.EntryTimestampUtc
                           }
                       End Function).
                OrderBy(Function(position) position.Symbol, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock
    End Function

    Public Function HasOpenPosition(symbol As String) As Boolean
        Dim normalizedSymbol = NormalizeSymbol(symbol)
        If String.IsNullOrWhiteSpace(normalizedSymbol) Then Return False

        SyncLock _sync
            Dim position As SimulationPosition = Nothing
            Return _simulationPositions.TryGetValue(normalizedSymbol, position) AndAlso
                   position IsNot Nothing AndAlso
                   position.Quantity > 0D
        End SyncLock
    End Function

    Private Function CombineSignals(
        symbol As String,
        price As Decimal,
        timestampUtc As DateTime,
        strategySignals As List(Of SpotBotStrategySignal),
        configuration As SpotBotConfiguration) As SpotBotSignal

        Dim gridIsActive = strategySignals.Any(Function(item) IsGridStrategySignal(item) AndAlso
                                                          item.Direction <> SpotBotSignalDirection.Hold)
        ' O Grid tem gestão própria de inventário e saídas por nível. Quando
        ' gera um sinal, ele não deve ser invalidado por uma estratégia de
        ' entrada diferente nem contar a mesma confirmação duas vezes.
        Dim workingSignals = If(gridIsActive,
                                strategySignals.Where(Function(item) IsGridStrategySignal(item)).ToList(),
                                strategySignals)
        Dim buySignals = workingSignals.Where(Function(item) item.Direction = SpotBotSignalDirection.Buy).ToList()
        Dim sellSignals = workingSignals.Where(Function(item) item.Direction = SpotBotSignalDirection.Sell).ToList()
        Dim activeCount = strategySignals.Where(Function(item) item.Direction <> SpotBotSignalDirection.Hold).Count()
        Dim direction As SpotBotSignalDirection = SpotBotSignalDirection.Hold
        Dim selected As List(Of SpotBotStrategySignal) = Nothing
        Dim score As Decimal = 0D

        Select Case If(gridIsActive, SpotBotCombinationMode.Any, configuration.CombinationMode)
            Case SpotBotCombinationMode.Any
                If buySignals.Sum(Function(item) item.Confidence) >= sellSignals.Sum(Function(item) item.Confidence) Then
                    direction = If(buySignals.Count > 0, SpotBotSignalDirection.Buy, SpotBotSignalDirection.Hold)
                    selected = buySignals
                Else
                    direction = SpotBotSignalDirection.Sell
                    selected = sellSignals
                End If

            Case SpotBotCombinationMode.All
                If workingSignals.Count > 0 AndAlso
                   buySignals.Count = workingSignals.Count Then
                    direction = SpotBotSignalDirection.Buy
                    selected = buySignals
                ElseIf workingSignals.Count > 0 AndAlso
                       sellSignals.Count = workingSignals.Count Then
                    direction = SpotBotSignalDirection.Sell
                    selected = sellSignals
                End If

            Case SpotBotCombinationMode.MinimumConfirmations
                Dim required = Math.Max(1, configuration.RequiredConfirmations)
                If buySignals.Count >= required AndAlso buySignals.Count > sellSignals.Count Then
                    direction = SpotBotSignalDirection.Buy
                    selected = buySignals
                ElseIf sellSignals.Count >= required AndAlso sellSignals.Count > buySignals.Count Then
                    direction = SpotBotSignalDirection.Sell
                    selected = sellSignals
                End If

            Case SpotBotCombinationMode.WeightedScore
                Dim buyScore = buySignals.Sum(Function(item) item.Confidence)
                Dim sellScore = sellSignals.Sum(Function(item) item.Confidence)
                If buyScore >= configuration.MinimumWeightedScore AndAlso buyScore > sellScore Then
                    direction = SpotBotSignalDirection.Buy
                    selected = buySignals
                    score = buyScore
                ElseIf sellScore >= configuration.MinimumWeightedScore AndAlso sellScore > buyScore Then
                    direction = SpotBotSignalDirection.Sell
                    selected = sellSignals
                    score = sellScore
                End If
        End Select

        If direction = SpotBotSignalDirection.Hold OrElse selected Is Nothing Then
            Return Nothing
        End If

        If score = 0D Then
            score = selected.Sum(Function(item) item.Confidence)
        End If

        Dim entryPrice = selected.Where(Function(item) item.EntryPrice > 0D).
            Select(Function(item) item.EntryPrice).
            DefaultIfEmpty(price).
            First()
        Dim stopPrice = selected.Where(Function(item) item.StopPrice > 0D).
            Select(Function(item) item.StopPrice).
            DefaultIfEmpty(0D).
            First()
        Dim supportPrice = selected.Where(Function(item) item.SupportPrice > 0D).
            Select(Function(item) item.SupportPrice).
            DefaultIfEmpty(0D).
            First()
        Dim takeProfitPrice = selected.Where(Function(item) item.TakeProfitPrice > 0D).
            Select(Function(item) item.TakeProfitPrice).
            DefaultIfEmpty(0D).
            First()
        Dim gridManaged = selected.Any(Function(item) item.GridManaged)
        Dim gridSpacingPercent = selected.Where(Function(item) item.GridManaged AndAlso item.GridSpacingPercent > 0D).
            Select(Function(item) item.GridSpacingPercent).
            DefaultIfEmpty(0D).
            First()

        Return New SpotBotSignal With {
            .Symbol = symbol,
            .TimestampUtc = timestampUtc,
            .Price = entryPrice,
            .EntryPrice = entryPrice,
            .StopPrice = stopPrice,
            .TakeProfitPrice = takeProfitPrice,
            .SupportPrice = supportPrice,
            .Direction = direction,
            .Confirmations = selected.Count,
            .ActiveStrategies = activeCount,
            .Score = score,
            .Reasons = selected.Where(Function(item) Not String.IsNullOrWhiteSpace(item.Reason)).Select(Function(item) item.Reason).ToList(),
            .StrategySignals = strategySignals,
            .SimulationOnly = configuration.SimulationOnly,
            .GridManaged = gridManaged,
            .GridBuyLevel = selected.Max(Function(item) item.GridBuyLevel),
            .GridTargetCeiling = selected.Max(Function(item) item.GridTargetCeiling),
            .GridSpacingPercent = gridSpacingPercent
        }
    End Function

    Private Shared Function IsGridStrategySignal(signal As SpotBotStrategySignal) As Boolean
        If signal Is Nothing Then Return False
        Return signal.GridManaged OrElse
               signal.Strategy = SpotBotStrategyKind.Grid OrElse
               signal.Strategy = SpotBotStrategyKind.GridRegime OrElse
               signal.Strategy = SpotBotStrategyKind.GridAdaptive
    End Function

    Private Shared Function CopyConfiguration(source As SpotBotConfiguration) As SpotBotConfiguration
        Dim copy As New SpotBotConfiguration With {
            .CombinationMode = source.CombinationMode,
            .RequiredConfirmations = source.RequiredConfirmations,
            .BollingerPeriod = source.BollingerPeriod,
            .BollingerStandardDeviations = source.BollingerStandardDeviations,
            .BollingerCandleMinutes = source.BollingerCandleMinutes,
            .BnfMovingAveragePeriod = source.BnfMovingAveragePeriod,
            .BnfMinimumDeviationPercent = source.BnfMinimumDeviationPercent,
            .WaveEmaPeriod = source.WaveEmaPeriod,
            .WaveSlopeLookback = source.WaveSlopeLookback,
            .WaveTouchTolerancePercent = source.WaveTouchTolerancePercent,
            .WaveMinimumSlopeDegrees = source.WaveMinimumSlopeDegrees,
            .WaveStrongSlopeDegrees = source.WaveStrongSlopeDegrees,
            .WaveMinimumRiskReward = source.WaveMinimumRiskReward,
            .WaveStructureLookback = source.WaveStructureLookback,
            .MinimumWeightedScore = source.MinimumWeightedScore,
            .Cooldown = source.Cooldown,
            .MaximumPriceHistory = source.MaximumPriceHistory,
            .EmaFastPeriod = source.EmaFastPeriod,
            .EmaSlowPeriod = source.EmaSlowPeriod,
            .RsiPeriod = source.RsiPeriod,
            .RsiOversold = source.RsiOversold,
            .RsiOverbought = source.RsiOverbought,
            .BreakoutPeriod = source.BreakoutPeriod,
            .GridSpacingPercent = source.GridSpacingPercent,
            .GridReferencePrice = source.GridReferencePrice,
            .GridRegimeLookback = source.GridRegimeLookback,
            .GridRegimeMaxRangePercent = source.GridRegimeMaxRangePercent,
            .GridRegimeMaxSlopePercent = source.GridRegimeMaxSlopePercent,
            .GridV2Lookback = source.GridV2Lookback,
            .GridV2VolatilityPeriod = source.GridV2VolatilityPeriod,
            .GridV2SpacingMinimumPercent = source.GridV2SpacingMinimumPercent,
            .GridV2SpacingMaximumPercent = source.GridV2SpacingMaximumPercent,
            .GridV2MaxRangePercent = source.GridV2MaxRangePercent,
            .GridV2MaxSlopePercent = source.GridV2MaxSlopePercent,
            .GridV2MaxLevels = source.GridV2MaxLevels,
            .GridV2LevelAllocationPercent = source.GridV2LevelAllocationPercent,
            .GridV2MaxExposurePercent = source.GridV2MaxExposurePercent,
            .GridV2BreakoutAtrMultiplier = source.GridV2BreakoutAtrMultiplier,
            .GridV2MinimumStopPercent = source.GridV2MinimumStopPercent,
            .GridV2StopVolatilityMultiplier = source.GridV2StopVolatilityMultiplier,
            .GridV2MaximumStopPercent = Math.Max(
                source.GridV2MinimumStopPercent,
                Math.Min(2D, source.GridV2MaximumStopPercent)),
            .GridV2EmaFilterEnabled = source.GridV2EmaFilterEnabled,
            .GridV2FastEmaPeriod = source.GridV2FastEmaPeriod,
            .GridV2SlowEmaPeriod = source.GridV2SlowEmaPeriod,
            .GridV2EmaMaxSpreadPercent = source.GridV2EmaMaxSpreadPercent,
            .GridV2EmaMaxSlopePercent = source.GridV2EmaMaxSlopePercent,
            .GridStrongEmergencyReentry = source.GridStrongEmergencyReentry,
            .GridV2MacroFilterEnabled = source.GridV2MacroFilterEnabled,
            .GridV2UseNearestSupportStop = source.GridV2UseNearestSupportStop,
            .GridV2SupportBufferAtr = source.GridV2SupportBufferAtr,
            .GridV2MinimumSupportDistancePercent = source.GridV2MinimumSupportDistancePercent,
             .GridV2StopConfirmationEnabled = source.GridV2StopConfirmationEnabled,
             .GridV2StopConfirmationCandles = Math.Max(1, source.GridV2StopConfirmationCandles),
             .GridV2StopEmergencyBufferPercent = Math.Max(0D, source.GridV2StopEmergencyBufferPercent),
            .GridV2RequireRejection = source.GridV2RequireRejection,
            .GridV2RiskPerTradePercent = source.GridV2RiskPerTradePercent,
            .GridV2ReserveQuotePercent = source.GridV2ReserveQuotePercent,
            .GridV2MaximumHoldingMinutes = Math.Max(0, source.GridV2MaximumHoldingMinutes),
            .GridV2RegimeExitEnabled = source.GridV2RegimeExitEnabled,
            .GridV2ProgressiveExposureEnabled = source.GridV2ProgressiveExposureEnabled,
            .GridV2ProgressiveExposureReductionPercent = Math.Min(100D, Math.Max(0D, source.GridV2ProgressiveExposureReductionPercent)),
            .GridV2PartialExitPercent = Math.Min(100D, Math.Max(1D, source.GridV2PartialExitPercent)),
            .GridV2RegimeReductionPercent = Math.Min(100D, Math.Max(1D, source.GridV2RegimeReductionPercent)),
            .GridV2TimeReductionPercent = Math.Min(100D, Math.Max(1D, source.GridV2TimeReductionPercent)),
            .GridV2BtcMildDeclineEnabled = source.GridV2BtcMildDeclineEnabled,
            .GridV2BtcMildDeclineMinimumPercent = Math.Max(0.1D, source.GridV2BtcMildDeclineMinimumPercent),
            .GridV2BtcMildDeclineMaximumPercent = Math.Max(
                Math.Max(0.1D, source.GridV2BtcMildDeclineMinimumPercent),
                source.GridV2BtcMildDeclineMaximumPercent),
            .BitcoinFlushProtectionEnabled = source.BitcoinFlushProtectionEnabled,
            .BitcoinFlushLookbackMinutes = source.BitcoinFlushLookbackMinutes,
            .BitcoinFlushDropPercent = source.BitcoinFlushDropPercent,
            .BitcoinFlushCandleDropPercent = source.BitcoinFlushCandleDropPercent,
            .BitcoinFlushVolumeMultiplier = source.BitcoinFlushVolumeMultiplier,
            .BitcoinFlushVolumeLookback = source.BitcoinFlushVolumeLookback,
            .BitcoinFlushPauseMinutes = source.BitcoinFlushPauseMinutes,
            .BitcoinDailyProtectionEnabled = source.BitcoinDailyProtectionEnabled,
            .BitcoinDailyDropPercent = source.BitcoinDailyDropPercent,
            .BitcoinDailyDrawdownPercent = source.BitcoinDailyDrawdownPercent,
            .BitcoinCrisisProtectionEnabled = source.BitcoinCrisisProtectionEnabled,
            .BitcoinCrisisDropPercent = Math.Max(0.1D, source.BitcoinCrisisDropPercent),
            .BitcoinCrisisDrawdownPercent = Math.Max(0.1D, source.BitcoinCrisisDrawdownPercent),
            .BitcoinCrisisRecoveryPercent = Math.Max(0.1D, source.BitcoinCrisisRecoveryPercent),
            .BitcoinCrisisRecoveryVolumeMultiplier = Math.Max(1.2D, source.BitcoinCrisisRecoveryVolumeMultiplier),
            .BitcoinCrisisRecoveryCandles = Math.Max(1, source.BitcoinCrisisRecoveryCandles),
            .ValueZoneFastEmaPeriod = source.ValueZoneFastEmaPeriod,
            .ValueZoneSlowEmaPeriod = source.ValueZoneSlowEmaPeriod,
            .ValueZoneAtrPeriod = source.ValueZoneAtrPeriod,
            .ValueZoneToleranceAtr = source.ValueZoneToleranceAtr,
            .ValueZoneMinimumRiskReward = source.ValueZoneMinimumRiskReward,
            .ValueZoneStructureLookback = source.ValueZoneStructureLookback,
            .ValueZoneRequireVwap = source.ValueZoneRequireVwap,
            .MomentumVolumeLookback = source.MomentumVolumeLookback,
            .MomentumVolumeMultiplier = source.MomentumVolumeMultiplier,
            .MomentumEmaPeriod = source.MomentumEmaPeriod,
            .MomentumRiskReward = source.MomentumRiskReward,
            .SimulationStartingQuote = source.SimulationStartingQuote,
            .SimulationAllocationPercent = source.SimulationAllocationPercent,
            .SimulationFeeRate = source.SimulationFeeRate,
            .SimulationSlippagePercent = Math.Min(5D, Math.Max(0D, source.SimulationSlippagePercent)),
            .SimulationSpreadPercent = Math.Min(10D, Math.Max(0D, source.SimulationSpreadPercent)),
            .SimulationExecutionDelaySeconds = Math.Max(0, source.SimulationExecutionDelaySeconds),
            .SimulationDynamicSlippageEnabled = source.SimulationDynamicSlippageEnabled,
            .SimulationDynamicSlippageMultiplier = Math.Min(10D, Math.Max(0D, source.SimulationDynamicSlippageMultiplier)),
            .SimulationMaximumSlippagePercent = Math.Min(10D, Math.Max(0D, source.SimulationMaximumSlippagePercent)),
            .SimulationVolumeParticipationPercent = Math.Min(100D, Math.Max(0D, source.SimulationVolumeParticipationPercent)),
            .SimulationOrderRejectionPercent = Math.Min(100D, Math.Max(0D, source.SimulationOrderRejectionPercent)),
            .SimulationPartialFillEnabled = source.SimulationPartialFillEnabled,
            .SimulationPartialFillProbabilityPercent = Math.Min(100D, Math.Max(0D, source.SimulationPartialFillProbabilityPercent)),
            .SimulationMinimumFillPercent = Math.Min(100D, Math.Max(1D, source.SimulationMinimumFillPercent)),
            .SimulationExitExecutionDelaySeconds = Math.Max(0, source.SimulationExitExecutionDelaySeconds),
            .SimulationApplyLatencyToExits = source.SimulationApplyLatencyToExits,
            .SimulationUseExecutionBook = source.SimulationUseExecutionBook,
            .SimulationPriceTickSize = Math.Max(0D, source.SimulationPriceTickSize),
            .SimulationQuantityStep = Math.Max(0D, source.SimulationQuantityStep),
            .SimulationMinimumNotional = Math.Max(0D, source.SimulationMinimumNotional),
            .SimulationMakerFeeRate = Math.Max(0D, source.SimulationMakerFeeRate),
            .SimulationTakerFeeRate = Math.Max(0D, source.SimulationTakerFeeRate),
            .SimulationUseTakerFee = source.SimulationUseTakerFee,
            .TakeProfitPercent = source.TakeProfitPercent,
            .StopLossPercent = source.StopLossPercent,
            .BreakEvenEnabled = source.BreakEvenEnabled,
            .BreakEvenTriggerPercent = source.BreakEvenTriggerPercent,
            .BreakEvenOffsetPercent = source.BreakEvenOffsetPercent,
            .TrailingStopEnabled = source.TrailingStopEnabled,
            .TrailingStopDistancePercent = source.TrailingStopDistancePercent,
            .ProtectiveOrdersEnabled = source.ProtectiveOrdersEnabled,
            .ProtectiveOrdersRequireExplicitApproval = source.ProtectiveOrdersRequireExplicitApproval,
            .ProtectiveOrdersExchange = If(source.ProtectiveOrdersExchange, "BINANCE"),
            .PaperTradingCheckpointSeconds = Math.Max(10, source.PaperTradingCheckpointSeconds),
            .RiskBrakeEnabled = source.RiskBrakeEnabled,
            .RiskBrakeSessionLossPercent = source.RiskBrakeSessionLossPercent,
            .RiskBrakeProfitLockEnabled = source.RiskBrakeProfitLockEnabled,
            .RiskBrakeProfitLockTriggerPercent = source.RiskBrakeProfitLockTriggerPercent,
            .RiskBrakeProfitGivebackPercent = source.RiskBrakeProfitGivebackPercent,
            .RiskBrakeMaxConsecutiveLosses = source.RiskBrakeMaxConsecutiveLosses,
            .RiskBrakePauseMinutes = source.RiskBrakePauseMinutes,
            .RiskBrakeCancelPendingEntries = source.RiskBrakeCancelPendingEntries,
            .RiskBrakeClosePositionsOnHardStop = source.RiskBrakeClosePositionsOnHardStop,
            .RiskBrakeUseUnrealizedPnl = source.RiskBrakeUseUnrealizedPnl,
            .PostExitCooldownMinutes = source.PostExitCooldownMinutes,
            .NewPositionProfitGateEnabled = source.NewPositionProfitGateEnabled,
            .MinimumNetProfitBeforeNewPositionPercent = Math.Max(0D, source.MinimumNetProfitBeforeNewPositionPercent),
            .NewPositionProfitGateFreePositions = Math.Max(0, source.NewPositionProfitGateFreePositions),
            .SimulationOnly = source.SimulationOnly,
            .UniverseMode = source.UniverseMode,
            .UniverseMaxAssets = source.UniverseMaxAssets,
            .UniverseMinimumQuoteVolume = source.UniverseMinimumQuoteVolume,
            .UniverseMinimumTrades24h = source.UniverseMinimumTrades24h
        }

        For Each kind In source.EnabledStrategies
            copy.EnabledStrategies.Add(kind)
        Next

        For Each symbol In source.ManualUniverseSymbols
            copy.ManualUniverseSymbols.Add(symbol)
        Next

        Return copy
    End Function

    Private Shared Function NormalizeSymbol(symbol As String) As String
        Return If(symbol, String.Empty).Trim().ToUpperInvariant()
    End Function

    Private Shared Function ResolveSignalStrategy(signal As SpotBotSignal) As String
        If signal Is Nothing Then Return "Desconhecida"

        Dim direction = signal.Direction
        Dim names = signal.StrategySignals.
            Where(Function(item) item IsNot Nothing AndAlso item.Direction = direction).
            Select(Function(item) StrategyDisplayName(item.Strategy)).
            Where(Function(item) Not String.IsNullOrWhiteSpace(item)).
            Distinct(StringComparer.OrdinalIgnoreCase).
            ToList()

        If names.Count = 0 Then
            Return If(signal.GridManaged, "Grid V2", "Desconhecida")
        End If

        Return String.Join(" + ", names)
    End Function

    Private Shared Function StrategyDisplayName(strategy As SpotBotStrategyKind) As String
        Select Case strategy
            Case SpotBotStrategyKind.BaseOriginalProtected
                Return "Bollinger Base"
            Case SpotBotStrategyKind.BollingerMeanReversion
                Return "Bollinger"
            Case SpotBotStrategyKind.GridAdaptive
                Return "Grid V2"
            Case SpotBotStrategyKind.GridRegime
                Return "Grid regime"
            Case SpotBotStrategyKind.WavePullback
                Return "Pullback EMA34"
            Case SpotBotStrategyKind.BreakoutRetest
                Return "Breakout + Reteste"
            Case SpotBotStrategyKind.MomentumVolume
                Return "Momentum volume"
            Case SpotBotStrategyKind.EmaCrossover
                Return "EMA"
            Case SpotBotStrategyKind.Rsi
                Return "RSI"
            Case SpotBotStrategyKind.Breakout
                Return "Breakout"
            Case SpotBotStrategyKind.Grid
                Return "Grid"
            Case SpotBotStrategyKind.BnfContrarian
                Return "BNF"
            Case SpotBotStrategyKind.ValueZonePullback
                Return "Pullback zona de valor"
            Case SpotBotStrategyKind.BtcMildDeclinePullback
                Return "Grid V2 (BTC leve queda)"
            Case Else
                Return strategy.ToString()
        End Select
    End Function

    Private NotInheritable Class SimulationPosition
        Public Property Symbol As String
        Public Property Strategy As String
        Public Property Quantity As Decimal
        Public Property EntryPrice As Decimal
        Public Property CostBasis As Decimal
        Public Property LastPrice As Decimal
        Public Property HighestPrice As Decimal
        Public Property SupportPrice As Decimal
        Public Property InitialStopPrice As Decimal
        Public Property StopPrice As Decimal
        Public Property TakeProfitPrice As Decimal
        Public Property GridManaged As Boolean
        Public Property GridLevelCount As Integer
        Public Property GridAnchorPrice As Decimal
        Public Property LastGridEntryPrice As Decimal
        Public Property GridSpacingPercent As Decimal
        Public Property GridLevels As New List(Of SpotBotGridLevel)()
        Public Property RegimeDeteriorationCount As Integer
        Public Property EntryTimestampUtc As DateTime
    End Class

    Private NotInheritable Class RsiCandleState
        Public Property StartUtc As DateTime
        Public Property Open As Decimal
        Public Property High As Decimal
        Public Property Low As Decimal
        Public Property Close As Decimal
        Public Property Volume As Decimal
    End Class

    Private NotInheritable Class CandleState
        Public Property StartUtc As DateTime
        Public Property Open As Decimal
        Public Property High As Decimal
        Public Property Low As Decimal
        Public Property Close As Decimal
        Public Property Volume As Decimal
    End Class

    Private NotInheritable Class WarmupRequirement
        Public Property Interval As String = String.Empty
        Public Property Limit As Integer
    End Class

    Private NotInheritable Class CandleAggregation
        Public Property StartUtc As DateTime
        Public Property Open As Decimal
        Public Property High As Decimal
        Public Property Low As Decimal
        Public Property Close As Decimal
        Public Property Volume As Decimal
    End Class

    Private NotInheritable Class BacktestPricePoint
        Public Sub New(timestampUtc As DateTime, price As Decimal)
            Me.TimestampUtc = timestampUtc
            Me.Price = price
        End Sub

        Public ReadOnly Property TimestampUtc As DateTime
        Public ReadOnly Property Price As Decimal
    End Class

    Private NotInheritable Class PendingBacktestEntry
        Public Property Signal As SpotBotSignal
        Public Property QueuedAtUtc As DateTime
        Public Property DueAtUtc As DateTime
    End Class

    Private NotInheritable Class PendingBacktestExit
        Public Property Observation As SpotBotStopObservation
        Public Property Symbol As String = String.Empty
        Public Property QueuedAtUtc As DateTime
        Public Property DueAtUtc As DateTime
        Public Property ExitReason As String = String.Empty
        Public Property Quantity As Decimal
        Public Property GridLevelEntryPrice As Decimal
    End Class
End Class
