import React, { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import './App.css';

// Фиксированный список логических сигналов,
// которые хотим видеть в интерфейсе.
const ANALOG_SIGNALS = [
  { key: 'I1', title: 'I1' },
  { key: 'I2', title: 'I2' },
  { key: 'I3', title: 'I3' },
  { key: 'U1', title: 'U1' },
  { key: 'U2', title: 'U2' },
  { key: 'U3', title: 'U3' },
];

function App() {
  const [signals, setSignals] = useState({}); // Храним аналоговые сигналы по логическому имени (I1, U2 и т.д.)
  const [coil, setCoil] = useState(false);    // Храним статус Coil
  const [status, setStatus] = useState("Connecting...");

  useEffect(() => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl("http://localhost:5225/modbusHub", {
        skipNegotiation: true,
        transport: signalR.HttpTransportType.WebSockets
      }) // URL твоего API
      .withAutomaticReconnect()
      .build();

    connection.start()
      .then(() => {
        setStatus("Connected");

        // Слушаем аналоговые данные
        connection.on("ReceiveOpcData", (data) => {
          // data приходит из C# как { name, nodeId, value, status, time }
          // value уже содержит нужное строковое представление (с запятой и т.п.)
          const logicalName = data.name || data.nodeId;

          setSignals(prev => ({
            ...prev,
            [logicalName]: {
              value: data.value,
              time: data.time
            }
          }));
        });

        // Слушаем 7-й сигнал (Coil)
        connection.on("ReceiveCoilStatus", (val) => {
          setCoil(val);
        });
      })
      .catch(err => setStatus("Error: " + err));

    return () => connection.stop();
  }, []);

  return (
    <div className="App">
      <header className="App-header">
        <div className={`badge ${status === "Connected" ? "green" : "red"}`}>
          Status: {status}
        </div>

        <div className="grid">
          {/* Фиксированные карточки для I1–I3, U1–U3 */}
          {ANALOG_SIGNALS.map(signal => {
            const data = signals[signal.key];
            return (
              <div key={signal.key} className="card">
                <h4>{signal.title}</h4>
                <p className="value">
                  {data && data.value != null ? data.value : '--'}
                </p>
                <span>{data ? data.time : '—'}</span>
              </div>
            );
          })}

          {/* Отдельная карточка для Coil */}
          <div className="card">
            <h4>Signal 7 (Coil)</h4>
            <div className={`coil-indicator ${coil ? "active" : ""}`}>
              {coil ? "ON" : "OFF"}
            </div>
          </div>
        </div>
      </header>
    </div>
  );
}

export default App;