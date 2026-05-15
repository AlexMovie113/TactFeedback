using System.Collections.Generic;
using UnityEngine;

namespace TactFeedback
{
    // Android BLE transport. Sends serialized HapticCommand packets to the glove peripheral.
    // Rate-limited to maxCommandsPerSecond; deduplicates identical consecutive commands.
    public class BLECommandTransport : MonoBehaviour
    {
        [Header("BLE Config")]
        [Tooltip("UUIDs must match glove firmware")]
        public string serviceUUID        = "0000FFE0-0000-1000-8000-00805F9B34FB";
        public string characteristicUUID = "0000FFE1-0000-1000-8000-00805F9B34FB";

        [Header("Rate limiting")]
        public int maxCommandsPerSecond = 60;
        public float watchdogTimeout    = 2f; // send stop if no command for this many seconds

        public bool IsConnected => _connected;

        bool   _connected;
        float  _sendInterval;
        float  _lastSendTime;
        float  _lastCommandTime;
        HapticCommand _lastSent;

#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject _blePlugin;
#endif

        Queue<HapticCommand> _queue = new Queue<HapticCommand>();

        void Awake()
        {
            _sendInterval = 1f / Mathf.Max(1, maxCommandsPerSecond);
        }

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _blePlugin = new AndroidJavaObject("com.tactfeedback.ble.BLEManager");
            _blePlugin.Call("initialize", serviceUUID, characteristicUUID);
            _blePlugin.Call("startScan");
#endif
        }

        void Update()
        {
            // Watchdog: if no command recently, send stop
            if (_connected && Time.time - _lastCommandTime > watchdogTimeout)
            {
                SendRaw(BLEProtocol.StopPacket());
                _lastCommandTime = Time.time;
            }

            if (_queue.Count == 0) return;
            if (Time.time - _lastSendTime < _sendInterval) return;

            HapticCommand cmd = _queue.Dequeue();
            if (IsDuplicate(cmd)) return;

            byte[] packet = BLEProtocol.Serialize(cmd);
            SendRaw(packet);

            _lastSent     = cmd;
            _lastSendTime = Time.time;
            _lastCommandTime = Time.time;
        }

        public void Send(HapticCommand cmd)
        {
            if (cmd.IsEmpty) return;
            _queue.Enqueue(cmd);
        }

        public void StopAll()
        {
            _queue.Clear();
            SendRaw(BLEProtocol.StopPacket());
        }

        void SendRaw(byte[] packet)
        {
            if (!_connected) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            sbyte[] signed = System.Array.ConvertAll(packet, b => (sbyte)b);
            _blePlugin?.Call("sendBytes", signed);
#else
            Debug.Log($"[BLE] TX {packet.Length}b: {System.BitConverter.ToString(packet)}");
#endif
        }

        bool IsDuplicate(HapticCommand cmd)
            => cmd.actuatorMask == _lastSent.actuatorMask
            && cmd.intensity    == _lastSent.intensity
            && cmd.frequency    == _lastSent.frequency
            && cmd.duration     == _lastSent.duration;

        // Called by native Android plugin via UnitySendMessage when connection changes.
        public void OnBLEConnected(string address)
        {
            _connected = true;
            Debug.Log($"[BLE] Connected: {address}");
        }

        public void OnBLEDisconnected(string _)
        {
            _connected = false;
            _queue.Clear();
        }

        void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _blePlugin?.Call("disconnect");
            _blePlugin?.Dispose();
#endif
        }
    }
}
