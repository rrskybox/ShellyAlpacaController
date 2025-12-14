using ASCOM;
using ASCOM.Common.DeviceInterfaces;
using ASCOM.ShellyRelayController.Switch;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace ShellyAlpacaController.DeviceAccess
{
    public class ShellyAlpacaController : ISwitchV3
    {
        internal const string DefaultIPAddress = "192.168.1.111";
        private static string DriverDescription = ""; // The value is set by the driver's class initialiser.
        internal Exception connectionException = null; // Record any exception thrown if the driver encounters an error when connecting to the hardware using Connect() or Disconnect

        public static string ipAddress { get; set; } = DefaultIPAddress; // IP Address of the Shelly Power Relay device

        //public bool Connecting => throw new NotImplementedException();
        public bool Connecting { get; set; } = false;
        public bool Connected { get; set; } = false;

        public List<StateValue> DeviceState
        {
            get
            {
                List<StateValue> dsList = new List<StateValue>();
                for (short i = 0; i<MaxSwitch; i++)
                {
                    string dsName = "GetSwitch"+i.ToString();
                    bool dsBool = GetSwitch(i);
                    dsList.Add(new StateValue() { Name = dsName, Value = dsBool });

                    dsName = "GetSwitchValue" + i.ToString();
                    double dsDouble = GetSwitchValue(i);
                    dsList.Add(new StateValue() { Name = dsName, Value = dsDouble });

                    dsName = "StateChangeComplete" + i.ToString();
                    dsBool = StateChangeComplete(i);
                    dsList.Add(new StateValue() { Name = dsName, Value = dsBool });

                }
                return dsList;
            }
        }

        #region Descriptive Properties
        public string Description
        {
            get
            {
                NetIO netIO = new NetIO(ipAddress);
                JAPI.Sys.GetConfigRequest scfgRequest = new JAPI.Sys.GetConfigRequest();
                string sjsnRequest = JsonConvert.SerializeObject(scfgRequest);
                string? sjsnResponse = netIO.SendCommand(sjsnRequest);
                if (sjsnResponse == null)
                {
                    return "Shelly Controller: No Response from Device";
                }
                JAPI.Sys.GetConfigResponse.Response sysRoot = JsonConvert.DeserializeObject<JAPI.Sys.GetConfigResponse.Response>(sjsnResponse);
                DriverDescription = sysRoot.src.Split('-')[0].Trim(new char[] { '"' });
                //LogMessage("Description Get", DriverDescription);
                return DriverDescription;
            }
        }

        public string DriverInfo
        {
            get
            {
                Version version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                string driverInfo = $"Shelly Relay Controller: Version: {version.Major}.{version.Minor}";
                //LogMessage("DriverInfo Get", driverInfo);
                return driverInfo;
            }
        }

        public short InterfaceVersion
        {
            // set by the driver wizard
            get
            {
                //LogMessage("InterfaceVersion Get", "3");
                return Convert.ToInt16("3");
            }
        }

        public string DriverVersion
        {
            get
            {
                Version version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                string driverVersion = $"{version.Major}.{version.Minor}";
                //LogMessage("DriverVersion Get", driverVersion);
                return driverVersion;
            }
        }

        public string Name
        {
            // TODO customise this device name as required
            get
            {
                string name = "Shelly Relay Controller";
                //LogMessage("Name Get", name);
                return name;
            }
        }

        #endregion

        #region Common Properties

        /// <summary>Returns the list of custom action names supported by this driver.</summary>
        /// <value>An ArrayList of strings (SafeArray collection) containing the names of supported actions.</value>
        public IList<string> SupportedActions
        {
            get
            {
                //LogMessage("SupportedActions Get", "Returning List");
                return
                [
                    "GetSwitchDescription",
                    "MaxSwitch",
                    "MinSwitchValue",
                    "MaxSwitchValue",
                    "GetSwitchValue",
                    "SetSwitchValue",
                    "SwitchStep",
                    "GetSwitchName",
                    "SetSwitchName",
                    "GetSwitch",
                    "SetSwitch",
                    "CanWrite"
                ];
            }
        }

        public string Action(string actionName, string actionParameters)
        {
            throw new ASCOM.NotImplementedException();
        }

        public void CommandBlind(string command, bool raw = false)
        {
            throw new ASCOM.NotImplementedException();
        }

        public bool CommandBool(string command, bool raw = false)
        {
            throw new ASCOM.NotImplementedException();
        }

        public string CommandString(string command, bool raw = false)
        {
            throw new ASCOM.NotImplementedException();
        }

        public void Connect()
        {
            if (Connected)
                return;
            Connecting = true;
            Connected = true;
            Connecting = false;
        }

        public void Disconnect()
        {
            if (!Connected)
                return;
            Connecting = true;
            Connected = false;
            Connecting = false;
        }

        public void Dispose()
        {
            throw new ASCOM.NotImplementedException();
        }

        #endregion

        #region ISwitch Implementation

        private short numSwitch = 0;

        /// <summary>
        /// The number of switches managed by this driver
        /// </summary>
        /// <returns>The number of devices managed by this driver.</returns>
        public short MaxSwitch
        {
            get
            {
                string driverDescription = Description;
                switch (driverDescription)
                {
                    case "shelly1":
                        numSwitch = 1;
                        break;
                    case "shelly2":
                        numSwitch = 2;
                        break;
                    case "shelly4":
                        numSwitch = 4;
                        break;
                    case "shellypro1pm":
                        numSwitch = 1;
                        break;
                    case "shellypro2pm":
                        numSwitch = 2;
                        break;
                    case "shellypro4pm":
                        numSwitch = 4;
                        break;
                    default:
                        numSwitch = 0;
                        break;
                }
                //LogMessage("MaxSwitch Get", numSwitch.ToString());
                return numSwitch;
            }
        }

        private string[] switchNames = new string[] { "Relay 0", "Relay 1", "Relay 2", "Relay 3" };

        /// <summary>
        /// Return the name of switch device n.
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>The name of the device</returns>
        public string GetSwitchName(short id)
        {
            Validate("GetSwitchName", id);
            //LogMessage("GetSwitchName", $"GetSwitchName({id})");
            NetIO netIO = new NetIO(ipAddress);
            JAPI.Switch.GetConfigRequest getCfgRequest = new JAPI.Switch.GetConfigRequest();
            getCfgRequest.id = 0;
            getCfgRequest.@params.id = id;
            var jsnResponse = netIO.SendCommand(JsonConvert.SerializeObject(getCfgRequest));
            JAPI.Switch.GetConfigResponse.Response setSwitchResponse =
                JsonConvert.DeserializeObject<JAPI.Switch.GetConfigResponse.Response>(jsnResponse);
            if (setSwitchResponse.error != null)
            {
                //LogMessage("GetSwitchName", $"GetSwitchName({id}) = Error: {setSwitchResponse.error.code}");
                throw new ASCOM.DriverException(setSwitchResponse.error.message);
            }
            if (setSwitchResponse.result.name != null)
            {
                switchNames[id] = setSwitchResponse.result.name;
            }
            return switchNames[id];
        }

        /// <summary>
        /// Set a switch device name to a specified value.
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <param name="name">The name of the device</param>
        public void SetSwitchName(short id, string name)
        {
            Validate("SetSwitchName", id);
            //LogMessage("SetSwitchName", $"SetSwitchName({id}) = {name}");
            switchNames[id] = name;
            NetIO netIO = new NetIO(ipAddress);
            JAPI.Switch.SetConfigRequest setCfgRequest = new JAPI.Switch.SetConfigRequest();
            setCfgRequest.id = 0;
            setCfgRequest.@params.id = id;
            setCfgRequest.@params.config.name = name;
            var jsnResponse = netIO.SendCommand(JsonConvert.SerializeObject(setCfgRequest));
            JAPI.Switch.SetConfigResponse.Response setSwitchResponse = JsonConvert.DeserializeObject<JAPI.Switch.SetConfigResponse.Response>(jsnResponse);
        }

        /// <summary>
        /// Gets the description of the specified switch device. This is to allow a fuller description of
        /// the device to be returned, for example for a tool tip.
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>
        /// String giving the device description.
        /// </returns>
        public string GetSwitchDescription(short id)
        {
            Validate("GetSwitchDescription", id);
            string driverDescription = Description;
            string switchDescription = "";
            switch (driverDescription)
            {
                case "shelly1":
                    switchDescription = "Shelly Single Relay Controller";
                    break;
                case "shelly2":
                    switchDescription = "Shelly Dual Relay Controller";
                    break;
                case "shelly4":
                    switchDescription = "Shelly Four Relay Controller";
                    break;
                case "shellypro1pm":
                    switchDescription = "Shelly Single Relay Controller";
                    break;
                case "shellypro2pm":
                    switchDescription = "Shelly Dual Relay Controller";
                    break;
                case "shellypro4pm":
                    switchDescription = "Shelly Four Relay Controller";
                    break;
                default:
                    switchDescription = "No Relay Switch Selected";
                    break;
            }
            //LogMessage("GetSwitchDescription Get", switchDescription);
            return switchDescription;
        }

        /// <summary>
        /// Reports if the specified switch device can be written to, default true.
        /// This is false if the device cannot be written to, for example a limit switch or a sensor.
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>
        /// <c>true</c> if the device can be written to, otherwise <c>false</c>.
        /// </returns>
        public bool CanWrite(short id)
        {
            bool writable = true;
            Validate("CanWrite", id);
            // default behavour is to report true
            //LogMessage("CanWrite", $"CanWrite({id}): {writable}");
            return true;
        }

        #endregion

        #region Boolean switch members

        /// <summary>
        /// Return the state of switch device id as a boolean
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>True or false</returns>
        public bool GetSwitch(short id)
        {
            NetIO netIO = new NetIO(ipAddress);
            Validate("GetSwitch", id);
            //LogMessage("GetSwitch", $"GetSwitch({id}) - not implemented");
            JAPI.Switch.GetStatusRequest statusRequest = new JAPI.Switch.GetStatusRequest();
            statusRequest.id = 0;
            statusRequest.@params.id = id;
            string jsnRequest = JsonConvert.SerializeObject(statusRequest);
            string jsnResponse = netIO.SendCommand(jsnRequest);
            JAPI.Switch.GetStatusResponse.Response statusResponse = JsonConvert.DeserializeObject<JAPI.Switch.GetStatusResponse.Response>(jsnResponse);
            return statusResponse.result.output;
        }

        /// <summary>
        /// Sets a switch controller device to the specified state, true or false.
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <param name="state">The required control state</param>
        public void SetSwitch(short id, bool state)
        {
            Validate("SetSwitch", id);
            if (!CanWrite(id))
            {
                var str = $"SetSwitch({id}) - Cannot Write";
                //LogMessage("SetSwitch", str);
                throw new MethodNotImplementedException(str);
            }
            //LogMessage("SetSwitch", $"SetSwitch({id}) = {state}");
            NetIO netIO = new NetIO(ipAddress);
            JAPI.Switch.SetSwitchRequest relayRequest = new JAPI.Switch.SetSwitchRequest();
            relayRequest.id = 0;
            relayRequest.@params.id = id;
            relayRequest.@params.on = state;
            string jsnRequest = JsonConvert.SerializeObject(relayRequest);
            string jsnResponse = netIO.SendCommand(jsnRequest);
            JAPI.Switch.SetSwitchResponse.Response relayResponse = JsonConvert.DeserializeObject<JAPI.Switch.SetSwitchResponse.Response>(jsnResponse);
            if (relayResponse.error != null)
            {
                //LogMessage("SetSwitch", $"SetSwitch({id}) = Error: {relayResponse.error.code}");
                throw new ASCOM.DriverException(relayResponse.error.message);
            }
            return;
        }

        #endregion

        #region Analogue members

        /// <summary>
        /// Returns the maximum value for this switch device, this must be greater than <see cref="MinSwitchValue"/>.
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>The maximum value to which this device can be set or which a read only sensor will return.</returns>
        public double MaxSwitchValue(short id)
        {
            Validate("MaxSwitchValue", id);
            //LogMessage("MaxSwitchValue", $"MaxSwitchValue({id}" + " 1.0");
            return 1.0;
        }

        /// <summary>
        /// Returns the minimum value for this switch device, this must be less than <see cref="MaxSwitchValue"/>
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>The minimum value to which this device can be set or which a read only sensor will return.</returns>
        public double MinSwitchValue(short id)
        {
            Validate("MinSwitchValue", id);
            //LogMessage("MinSwitchValue", $"MinSwitchValue({id}" + " 0.0");
            return 0.0;
        }

        /// <summary>
        /// Returns the step size that this device supports (the difference between successive values of the device).
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>The step size for this device.</returns>
        public double SwitchStep(short id)
        {
            Validate("SwitchStep", id);
            //LogMessage("SwitchStep", $"SwitchStep({id}" + " 1.0");
            return 1.0;
        }

        /// <summary>
        /// Returns the value for switch device id as a double
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <returns>The value for this switch, this is expected to be between <see cref="MinSwitchValue"/> and
        /// <see cref="MaxSwitchValue"/>.</returns>
        public double GetSwitchValue(short id)
        {
            double switchValue = 0.0;
            Validate("GetSwitchValue", id);
            NetIO netIO = new NetIO(ipAddress);
            Validate("GetSwitch", id);
            JAPI.Switch.GetStatusRequest statusRequest = new JAPI.Switch.GetStatusRequest();
            statusRequest.id = 0;
            statusRequest.@params.id = id;
            string jsnRequest = JsonConvert.SerializeObject(statusRequest);
            string jsnResponse = netIO.SendCommand(jsnRequest);
            JAPI.Switch.GetStatusResponse.Response statusResponse = JsonConvert.DeserializeObject<JAPI.Switch.GetStatusResponse.Response>(jsnResponse);
            if (statusResponse.result.output == false)
                switchValue = 0.0;
            else
                switchValue = 1.0;
            //LogMessage("GetSwitchValue", $"GetSwitchValue({id}" + $"Value {switchValue}");
            return switchValue;
        }

        /// <summary>
        /// Set the value for this device as a double.
        /// </summary>
        /// <param name="id">The device number (0 to <see cref="MaxSwitch"/> - 1)</param>
        /// <param name="value">The value to be set, between <see cref="MinSwitchValue"/> and <see cref="MaxSwitchValue"/></param>
        public void SetSwitchValue(short id, double value)
        {
            Validate("SetSwitchValue", id, value);
            if (!CanWrite(id))
            {
                //LogMessage("SetSwitchValue", $"SetSwitchValue({id}) - Cannot write");
                throw new ASCOM.MethodNotImplementedException($"SetSwitchValue({id}) - Cannot write");
            }
            NetIO netIO = new NetIO(ipAddress);
            JAPI.Switch.SetSwitchRequest relayRequest = new JAPI.Switch.SetSwitchRequest();
            relayRequest.id = 0;
            relayRequest.@params.id = id;
            if (value == 0.0)
                relayRequest.@params.on = false;
            else
                relayRequest.@params.on = true;
            string jsnRequest = JsonConvert.SerializeObject(relayRequest);
            string jsnResponse = netIO.SendCommand(jsnRequest);
            JAPI.Switch.SetSwitchResponse.Response relayResponse = JsonConvert.DeserializeObject<JAPI.Switch.SetSwitchResponse.Response>(jsnResponse);
            if (relayResponse.error != null)
            {
                //LogMessage("SetSwitchValue", $"SetSwitchValue({id}) = Error: {relayResponse.error.code}");
                throw new ASCOM.DriverException(relayResponse.error.message);
            }
            //LogMessage("SetSwitchValue", $"SetSwitchValue({id}) = {value}");
            return;
        }

        #endregion

        #region Async members

        /// <summary>
        /// Set a boolean switch's state asynchronously
        /// </summary>
        /// <exception cref="MethodNotImplementedException">When CanAsync(id) is false.</exception>
        /// <param name="id">Switch number.</param>
        /// <param name="state">New boolean state.</param>
        /// <remarks>
        /// <p style="color:red"><b>This is an optional method and can throw a <see cref="MethodNotImplementedException"/> when <see cref="CanAsync(short)"/> is <see langword="false"/>.</b></p>
        /// </remarks>
        public void SetAsync(short id, bool state)
        {
            Validate("SetAsync", id);
            if (!CanAsync(id))
            {
                var message = $"SetAsync({id}) - Switch cannot operate asynchronously";
                //LogMessage("SetAsync", message);
                throw new MethodNotImplementedException(message);
            }

            // Implement async support here if required
            //LogMessage("SetAsync", $"SetAsync({id}) = {state} - not implemented");
            throw new MethodNotImplementedException("SetAsync");
        }

        /// <summary>
        /// Set a switch's value asynchronously
        /// </summary>
        /// <param name="id">Switch number.</param>
        /// <param name="value">New double value.</param>
        /// <p style="color:red"><b>This is an optional method and can throw a <see cref="MethodNotImplementedException"/> when <see cref="CanAsync(short)"/> is <see langword="false"/>.</b></p>
        /// <exception cref="MethodNotImplementedException">When CanAsync(id) is false.</exception>
        /// <remarks>
        /// <p style="color:red"><b>This is an optional method and can throw a <see cref="MethodNotImplementedException"/> when <see cref="CanAsync(short)"/> is <see langword="false"/>.</b></p>
        /// </remarks>
        public void SetAsyncValue(short id, double value)
        {
            Validate("SetSwitchValue", id, value);
            if (!CanWrite(id))
            {
                //LogMessage("SetSwitchValue", $"SetSwitchValue({id}) - Cannot write");
                throw new ASCOM.MethodNotImplementedException($"SetSwitchValue({id}) - Cannot write");
            }

            // Implement async support here if required
            //LogMessage("SetSwitchValue", $"SetSwitchValue({id}) = {value} - not implemented");
            throw new ASCOM.MethodNotImplementedException("SetSwitchValue");
        }

        /// <summary>
        /// Flag indicating whether this switch can operate asynchronously.
        /// </summary>
        /// <param name="id">Switch number.</param>
        /// <returns>True if the switch can operate asynchronously.</returns>
        /// <exception cref="MethodNotImplementedException">When CanAsync(id) is false.</exception>
        /// <remarks>
        /// <p style="color:red"><b>This is a mandatory method and must not throw a <see cref="MethodNotImplementedException"/>.</b></p>
        /// </remarks>
        public bool CanAsync(short id)
        {
            const bool ASYNC_SUPPORT_DEFAULT = false;

            Validate("CanAsync", id);

            // Default behaviour is not to support async operation
            //LogMessage("CanAsync", $"CanAsync({id}): {ASYNC_SUPPORT_DEFAULT}");
            return ASYNC_SUPPORT_DEFAULT;
        }

        /// <summary>
        /// Completion variable for asynchronous switch state change operations.
        /// </summary>
        /// <param name="id">Switch number.</param>
        /// <exception cref="OperationCancelledException">When an in-progress operation is cancelled by the <see cref="CancelAsync(short)"/> method.</exception>
        /// <returns>False while an asynchronous operation is underway and true when it has completed.</returns>
        /// <remarks>
        /// <p style="color:red"><b>This is a mandatory method and must not throw a <see cref="MethodNotImplementedException"/>.</b></p>
        /// </remarks>
        public bool StateChangeComplete(short id)
        {
            const bool STATE_CHANGE_COMPLETE_DEFAULT = true;

            Validate("StateChangeComplete", id);
            //LogMessage("StateChangeComplete", $"StateChangeComplete({id}) - Returning {STATE_CHANGE_COMPLETE_DEFAULT}");
            return STATE_CHANGE_COMPLETE_DEFAULT;
        }

        /// <summary>
        /// Cancels an in-progress asynchronous state change operation.
        /// </summary>
        /// <param name="id">Switch number.</param>
        /// <exception cref="MethodNotImplementedException">When it is not possible to cancel an asynchronous change.</exception>
        /// <remarks>
        /// <p style="color:red"><b>This is an optional method and can throw a <see cref="MethodNotImplementedException"/>.</b></p>
        /// This method must be implemented if it is possible for the device to cancel an asynchronous state change operation, otherwise it must throw a <see cref="MethodNotImplementedException"/>.
        /// </remarks>
        public void CancelAsync(short id)
        {
            Validate("CancelAsync", id);
            //LogMessage("CancelAsync", $"CancelAsync({id}) - not implemented");
            throw new MethodNotImplementedException("CancelAsync");
        }

        #endregion

        #region private methods

        private void Validate(string message, short id)
        {
            if (id < 0 || id >= numSwitch)
            {
                //LogMessage(message, string.Format("Switch {0} not available, range is 0 to {1}", id, numSwitch - 1));
                throw new InvalidValueException(message, id.ToString(), string.Format("0 to {0}", numSwitch - 1));
            }
        }

        private void Validate(string message, short id, double value)
        {
            Validate(message, id);
            var min = MinSwitchValue(id);
            var max = MaxSwitchValue(id);
            if (value < min || value > max)
            {
                // LogMessage(message, string.Format("Value {1} for Switch {0} is out of the allowed range {2} to {3}", id, value, min, max));
                throw new InvalidValueException(message, value.ToString(), string.Format("Switch({0}) range {1} to {2}", id, min, max));
            }
        }
        #endregion
    }

}
