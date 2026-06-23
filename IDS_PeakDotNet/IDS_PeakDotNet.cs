using System;
using System.Runtime.Serialization;
using System.ComponentModel;
using System.Windows.Controls;
using System.IO;
using System.Reflection;
using System.Threading.Channels;
using System.Diagnostics;
using peak.core;
using peak.ipl;
using System.Drawing;
using System.Windows.Ink;
using System.Windows;
using peak;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Media.Media3D;
namespace SONY.SVision
{
	[DataContract(Namespace = "")]
	public class IDS_PeakDotNet : SVisionImageInputPlugIn
	{
		[Category("PlugIn Info")]
		public override string Version { get => "1.1.4"; }

		[Category("PlugIn Info")]
		public override string Comment { get => "support Exposure , not support Gain"; }

        private static peak.ipl.ImageConverter imageConverter;
        private static readonly peak.ipl.PixelFormat targetPixelFormat = new peak.ipl.PixelFormat(peak.ipl.PixelFormatName.BGR8);
		private static Dictionary<string, peak.core.DataStream> Dict_DataStreams = new Dictionary<string, peak.core.DataStream>();
		private static Dictionary<string, peak.core.Device> Dict_device = new Dictionary<string, peak.core.Device>();

		/// <summary>
		/// �I�[�v�����Ɋi�[�����J����ID�̃��X�g
		/// virtual�ł͂Ȃ��������K�{�Ƃ���
		/// </summary>
		/// 
		public static string[] IDList { get; set; } = null;
        /// <summary>
        /// �J����ID���X�g�擾�֐�
        /// ID���X�g�̓I�[�v�����ɍ쐬����A�ʏ�͍쐬�ς̃��X�g��Ԃ����A
        /// refresh������true�ɂ��ČĂԂ�ID���X�g�������I�̍č쐬�o����B 
        /// virtual�ł͂Ȃ��������K�{�Ƃ���
        /// </summary>
        /// <param name="refresh">ID���X�g���Ď擾����w��</param>
        /// <returns>ID���X�g</returns>
        
        public static string[] GetIDList(bool refresh = false)
        {
            try
            {
                peak.Library.Initialize();
                var deviceManager = peak.DeviceManager.Instance();
                deviceManager.Update();

                if (!deviceManager.Devices().Any())
                {
                    peak.Library.Close();
                    return new string[0];
                }
                List<string> deviceList = new List<string>();
                uint i = 0;
                foreach (var deviceDescriptor in deviceManager.Devices())
                {
                    string deviceInfo = deviceDescriptor.ModelName() + " ("
                                        + deviceDescriptor.SerialNumber() + ")";
                    deviceList.Add(deviceInfo);
                    ++i;
                }
                peak.Library.Close();

                return deviceList.ToArray();
            }
            catch (System.TypeInitializationException ex)
            {
                Console.WriteLine($"TypeInitializationException: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
					
				}
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception: {ex.Message}");
                return null;
            }
        }


		public double TimeOut
		{
			get => m_ExposureTime + 1000;
		}

        [DataMember]
        private int m_DeviceNo;
        [Category("Setup")]
        public int DeviceNo
        {
            get => m_DeviceNo;
            set
            {
                if (m_DeviceNo != value)
                {
                    m_DeviceNo = value;
                    IsModified = true;
                }
            }
        }

        public IDS_PeakDotNet()
		{

            ImageWidth = 1920;
			ImageHeight = 1200;
            
		}

        private IDSPeakCameraEditor m_Editor;
        protected override UserControl OnStartEdit()
        {
            m_Editor = new IDSPeakCameraEditor(this);
            return m_Editor;
        }
        ~IDS_PeakDotNet()
		{
			Close();
		}

		public static string settingPath = "iDSIDSetting.csv";

		//void makeSettingFile(string filePath)
		//{
		//	StreamWriter sr = new StreamWriter(filePath);
		//	string header = "";

		//	for ( int i = 0 ; i < Enum.GetNames(typeof(CameraSettingCls)).Length ; i++ ) {
		//		header += Enum.GetName(typeof(CameraSettingCls), i);
		//		header += ",";
		//	}
		//	header += "\r\n";
		//	sr.Write(header);

		//	for ( int i = 0 ; i < 2 ; i++ ) {
		//		string str = "";
		//		for ( int n = 0 ; n < Enum.GetNames(typeof(CameraSettingCls)).Length ; n++ ) {
		//			if ( n == 0 ) {
		//				str = i.ToString();
		//				str += ",";
		//			} else
		//				str += "";
		//		}
		//		str += "\r\n";
		//		sr.Write(str);
		//	}
		//	sr.Close();
		//}

		public enum CameraSettingCls
		{
			No,
			ID,
		}

		//bool readSettingFile(ref List<string[]> CameraID)
		//{
		//	bool ret = true;
		//	CameraID = new List<string[]>();
		//	try {
		//		// csv�t�@�C�����J��
		//		string filePath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "\\" + settingPath;
		//		if ( !File.Exists(filePath) )
		//			makeSettingFile(filePath);

		//		using ( var sr = new StreamReader(filePath) ) {
		//			int i = 0;
		//			// �X�g���[���̖����܂ŌJ��Ԃ�
		//			while ( !sr.EndOfStream ) {
		//				// �t�@�C�������s�ǂݍ���
		//				var line = sr.ReadLine();
		//				if ( line != null ) {  // �ǂݍ��񂾈�s���J���}���ɕ����Ĕz��Ɋi�[����
		//					var values = line.Split(',');

		//					string[] Data = new string[Enum.GetNames(typeof(CameraSettingCls)).Length];
		//					if ( i > 0 ) {
		//						int.Parse(values[(int)CameraSettingCls.No]);
		//						Data[(int)CameraSettingCls.No] = values[(int)CameraSettingCls.No];
		//						Data[(int)CameraSettingCls.ID] = values[(int)CameraSettingCls.ID];
		//						CameraID.Add(Data);
		//					}
		//					i++;
		//				}
		//			}
		//		}
		//	} catch ( System.Exception e ) {
		//		LastErrorMessage = new SVisionErrorMessage(this.GetType(), SVisionErrorMessage.ErrorCategories.Exception, 18, Properties.Resources.SVisionImageInputPlugIn_ERROR18, e.Message);
		//		return false;
		//	}
		//	return ret;
		//}
		private string GetDevice()//3
        {
            string device = (string)SVisionDeviceManager.GetDevice(this);
			if ( device == "" )
				LastErrorMessage = new SVisionErrorMessage(this.GetType(), SVisionErrorMessage.ErrorCategories.Others, 1, Properties.Resources.SVisionImageInputPlugIn_ERROR1_1 + DeviceID + Properties.Resources.SVisionImageInputPlugIn_ERROR1_2);

			return device;

		}
		public override object OpenDevice(string param) //1
		{
           peak.Library.Initialize();
            
            // Parse DeviceID which is in format "index: ModelName (SerialNumber)"
            string return_serialNumber = "";
            string serialNumber = "";
            try 
            {
                int startIndex = DeviceID.IndexOf('(');
                int endIndex = DeviceID.IndexOf(')');
                if (startIndex >= 0 && endIndex >= 0)
                {
                    serialNumber = DeviceID.Substring(startIndex + 1, endIndex - startIndex - 1);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing device ID: {ex.Message}");
                peak.Library.Close();
                return "";
            }

            var deviceManager = peak.DeviceManager.Instance();
            deviceManager.Update();
            if (!deviceManager.Devices().Any())
            {
                Console.WriteLine("No device found. Exiting program.");
                peak.Library.Close();
                return "";
            }

            try
            {
                // Find device by serial number
                int deviceIndex = -1;
                for (int i = 0; i < deviceManager.Devices().Count(); i++)
                {
                    if (deviceManager.Devices()[i].SerialNumber() == serialNumber)
                    {
                        deviceIndex = i;
                        break;
                    }
                }

                if (deviceIndex == -1)
                {
                    Console.WriteLine($"Device with serial number {serialNumber} not found");
                    peak.Library.Close();
                    return "";
                }

                peak.core.Device device = deviceManager.Devices()[deviceIndex].OpenDevice(peak.core.DeviceAccessType.Control);
                Dict_device[serialNumber] = device;
				return_serialNumber = serialNumber;
                var dataStreams = device.DataStreams();
                // get the remote device node map
                var nodeMapRemoteDevice = device.RemoteDevice().NodeMaps()[0];
                //Debug.WriteLine("DeviceNo = " + DeviceNo);
                // print resolution
                var width1 = nodeMapRemoteDevice.FindNode<peak.core.nodes.IntegerNode>("Width").Value();
                var height1 = nodeMapRemoteDevice.FindNode<peak.core.nodes.IntegerNode>("Height").Value();
                ImageWidth = (int)width1;
                ImageHeight = (int)height1;

                string resolution = "Max. resolution (w x h): " + width1 + " x " + height1;
                imageConverter = new peak.ipl.ImageConverter();
                var inputPixelFormat = (peak.ipl.PixelFormatName)nodeMapRemoteDevice
                                        .FindNode<peak.core.nodes.EnumerationNode>("PixelFormat")
                                        .CurrentEntry()
                                        .Value();
                imageConverter.PreAllocateConversion(inputPixelFormat, targetPixelFormat, (uint)ImageWidth, (uint)ImageHeight);
                init_user_0(nodeMapRemoteDevice);
                init_software_trigger(nodeMapRemoteDevice);
                peak.core.DataStream dataStream = dataStreams[0].OpenDataStream();
                Dict_DataStreams[serialNumber] = dataStream;
                var bufferCountMax = dataStream.NumBuffersAnnouncedMinRequired() +1;
                for (var bufferCount = 0; bufferCount < bufferCountMax; ++bufferCount)
                {
                    UInt32 payloadSize = Convert.ToUInt32(nodeMapRemoteDevice.FindNode<peak.core.nodes.IntegerNode>("PayloadSize").Value());
                    var buffer = dataStream.AllocAndAnnounceBuffer(payloadSize, IntPtr.Zero);
                    dataStream.QueueBuffer(buffer);
                }
                dataStream.StartAcquisition();
                nodeMapRemoteDevice.FindNode<peak.core.nodes.CommandNode>("AcquisitionStart").Execute();
                nodeMapRemoteDevice.FindNode<peak.core.nodes.CommandNode>("AcquisitionStart").WaitUntilDone();

            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error triggering software: {ex.Message}");
                LastErrorMessage = new SVisionErrorMessage(this.GetType(), SVisionErrorMessage.ErrorCategories.Others, 17, Properties.Resources.SVisionImageInputPlugIn_ERROR17_1 + DeviceID + ex.Message);
            }

            return return_serialNumber;
		}
		private void init_user_0(peak.core.NodeMap Device)
		{
			try
			{
				Device.FindNode<peak.core.nodes.EnumerationNode>("UserSetSelector").SetCurrentEntry("UserSet0");
				Device.FindNode<peak.core.nodes.CommandNode>("UserSetLoad").Execute();
				Device.FindNode<peak.core.nodes.CommandNode>("UserSetLoad").WaitUntilDone();
			}
			catch (Exception e)
			{
				LastErrorMessage = new SVisionErrorMessage(this.GetType(), SVisionErrorMessage.ErrorCategories.Others, 17, Properties.Resources.SVisionImageInputPlugIn_ERROR17_1 + DeviceID + Properties.Resources.SVisionImageInputPlugIn_ERROR17_2, e.Message);
				Log += string.Format(DeviceID + Properties.Resources.SVisionImageInputPlugIn_ERROR17_2, e.Message);
			}

		}
		private void init_software_trigger(peak.core.NodeMap Device)
		{
			var allEntriesSelector = Device.FindNode<peak.core.nodes.EnumerationNode>("TriggerSelector").Entries();
			List<string> availableEntriesSelector = new List<string>();
			for (int i = 0; i < allEntriesSelector.Count(); ++i)
			{
				if ((allEntriesSelector[i].AccessStatus() != peak.core.nodes.NodeAccessStatus.NotAvailable)
						&& (allEntriesSelector[i].AccessStatus() != peak.core.nodes.NodeAccessStatus.NotImplemented))
				{
					availableEntriesSelector.Add(allEntriesSelector[i].SymbolicValue());
				}
			}

			try
			{
				Device.FindNode<peak.core.nodes.EnumerationNode>("TriggerSelector").SetCurrentEntry("ExposureStart");
			}
			catch (Exception ex)
			{
			}
			var allEntriesTriggerSource = Device.FindNode<peak.core.nodes.EnumerationNode>("TriggerSource").Entries();
			List<string> availableEntriesTriggerSource = new List<string>();
			for (int i = 0; i < allEntriesTriggerSource.Count(); ++i)
			{
				if ((allEntriesTriggerSource[i].AccessStatus() != peak.core.nodes.NodeAccessStatus.NotAvailable)
						&& (allEntriesTriggerSource[i].AccessStatus() != peak.core.nodes.NodeAccessStatus.NotImplemented))
				{
					availableEntriesTriggerSource.Add(allEntriesTriggerSource[i].SymbolicValue());
				}
			}
			Device.FindNode<peak.core.nodes.EnumerationNode>("TriggerSource").SetCurrentEntry("Software");
			string valueTriggerMode = Device.FindNode<peak.core.nodes.EnumerationNode>("TriggerMode").CurrentEntry().SymbolicValue();
			var allEntriesTriggerMode = Device.FindNode<peak.core.nodes.EnumerationNode>("TriggerMode").Entries();
			List<string> availableEntriesTriggerMode = new List<string>();
			for (int i = 0; i < allEntriesTriggerMode.Count(); ++i)
			{
				if ((allEntriesTriggerMode[i].AccessStatus() != peak.core.nodes.NodeAccessStatus.NotAvailable)
						&& (allEntriesTriggerMode[i].AccessStatus() != peak.core.nodes.NodeAccessStatus.NotImplemented))
				{
					availableEntriesTriggerMode.Add(allEntriesTriggerMode[i].SymbolicValue());
				}
			}
			// Set TriggerMode to "On"
			Device.FindNode<peak.core.nodes.EnumerationNode>("TriggerMode").SetCurrentEntry("On");
		}

        public void CloseCamera(string camera_name)
        {

            peak.core.Device device = Dict_device[camera_name];
			peak.core.DataStream dataStream = Dict_DataStreams[camera_name];

			Debug.WriteLine("--- [BackEnd] Close device");
			// If device was opened, try to stop acquisition
			//if (device != null)
			//{
			//	try
			//	{
			//		var remoteNodeMap = device.RemoteDevice().NodeMaps()[0];
			//		remoteNodeMap.FindNode<peak.core.nodes.CommandNode>("AcquisitionStop").Execute();
			//		remoteNodeMap.FindNode<peak.core.nodes.CommandNode>("AcquisitionStop").WaitUntilDone();
			//	}
			//	catch (Exception e)
			//	{
			//		Debug.WriteLine("--- [BackEnd] Exception: " + e.Message);

			//	}
			//}

			//If datastream was opened, try to stop it and revoke its image buffers

			if (dataStream != null)
			{
				try
				{
					dataStream.KillWait();
					//dataStream.StopAcquisition(peak.core.AcquisitionStopMode.Default);
					dataStream.Flush(peak.core.DataStreamFlushMode.DiscardAll);

					foreach (var buffer in dataStream.AnnouncedBuffers())
					{
						dataStream.RevokeBuffer(buffer);
					}
				}
				catch (Exception e)
				{
					Debug.WriteLine("--- [BackEnd] Exception: " + e.Message);
				}
			}
			if (device != null)
			{

				try
				{
					// Unlock parameters after acquisition stop
					var nodeMapRemoteDevice = device.RemoteDevice().NodeMaps()[0];
					nodeMapRemoteDevice.FindNode<peak.core.nodes.IntegerNode>("TLParamsLocked").SetValue(0);
				}
				catch (Exception e)
				{
					Debug.WriteLine("--- [BackEnd] Exception: " + e.Message);
				}
			}

			}
        public override bool CloseDevice(object device)
        {
			string camera_name = GetDevice();
			if (!string.IsNullOrEmpty(camera_name))
			{
				//CloseCamera(camera_name);

				Dict_device.Remove(camera_name);
				Dict_DataStreams.Remove(camera_name);

				if (Dict_device.Count == 0 && Dict_DataStreams.Count == 0)
				{
					peak.Library.Close();
                    peak.Library.Close();
                }
			}

			return true;
        }

        protected override bool OnOpened() //2
		{
            string camera = GetDevice();
			bool ret = camera != "";

			return ret;
		}
		protected override bool OnClosed()
		{
			bool ret = true;
			return ret;
		}


		public bool setFPS(int fps)
		{
            bool ret = true;
            try
            {
                string cameraID = GetDevice();
				peak.core.Device camera = Dict_device[cameraID];
				var nodeMapRemoteDevice = camera.RemoteDevice().NodeMaps()[0];
				nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("AcquisitionFrameRate").SetValue(fps);
            }
            catch (Exception e)
            {
                var strError = e.Message;
                // ...
            }
            return ret;
        }
		public override bool GetTriggerMode(out SVisionImageInputPlugIn.TriggerMode mode)
		{
            bool ret = true;
            mode = 0.0;
            return ret;
        }
		public override bool SetTriggerMode(SVisionImageInputPlugIn.TriggerMode mode) //4
		{
            bool ret = true;
            return ret;
		}
		public override bool GetExposureTime(out double exposureTimeIn_msec)
		{
            bool ret = true;
            exposureTimeIn_msec = 0.0;
			string cameraID = GetDevice();
			peak.core.Device camera = Dict_device[cameraID];
			var nodeMapRemoteDevice = camera.RemoteDevice().NodeMaps()[0];
			// Get the current exposure time
			exposureTimeIn_msec = nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").Value();
            return ret;
        }
		public override bool SetExposureTime(double exposureTimeIn_msec) //5
		{
            bool ret = true;
            string cameraID = GetDevice();
			peak.core.Device camera = Dict_device[cameraID];
			var nodeMapRemoteDevice = camera.RemoteDevice().NodeMaps()[0];
			double minExposureTime = 0;
            double maxExposureTime = 0;
			double incExposureTime = 0;

			minExposureTime = nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").Minimum();
            maxExposureTime = nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").Maximum();

			try
			{
				nodeMapRemoteDevice.FindNode<peak.core.nodes.EnumerationNode>("ExposureAuto").SetCurrentEntry("Off");
			}
			catch (Exception ex)
			{
				// Handle the exception (e.g., log the error or display a message)
			}
			try
			{
				nodeMapRemoteDevice.FindNode<peak.core.nodes.EnumerationNode>("FocusAuto").SetCurrentEntry("Off");
			}
			catch (Exception ex)
			{
				// Handle the exception (e.g., log the error or display a message)
			}
			if (nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").HasConstantIncrement())
			{
				incExposureTime = nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").Increment();
			}
			else
			{
				// If there is no increment, it might be useful to choose a suitable increment for a GUI control element (e.g. a slider)
				incExposureTime = 1000;
			}
			if (minExposureTime < exposureTimeIn_msec && exposureTimeIn_msec < maxExposureTime)
            {
				// Get the current exposure time
				double exposureTime = nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").Value();
				if (Math.Abs(exposureTime - exposureTimeIn_msec)> incExposureTime)
				{
					nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").SetValue(exposureTimeIn_msec);
                    System.Threading.Thread.Sleep(200);
				}
			}
			
			return ret;
        }
		public override bool SetGain(double gain) //6
		{
			bool ret = true;
            //peak.core.Device camera = GetDevice();
            //var nodeMapRemoteDevice = camera.RemoteDevice().NodeMaps()[0];
            // Before accessing Gain, make sure GainSelector is set correctly
            // Set GainSelector to "AnalogAll"
            //nodeMapRemoteDevice.FindNode<peak.core.nodes.EnumerationNode>("GainSelector").SetCurrentEntry("AnalogAll");

            // Set Gain to 1.0
            //nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("Gain").SetValue(gain);

            return ret;
		}
		public override bool GetGain(out double gain)
		{
            bool ret = true;
			gain = 0.0;
			//peak.core.Device camera = GetDevice();
			//var nodeMapRemoteDevice = camera.RemoteDevice().NodeMaps()[0];
            // Before accessing Gain, make sure GainSelector is set correctly
            // Set GainSelector to "AnalogAll"
            //nodeMapRemoteDevice.FindNode<peak.core.nodes.EnumerationNode>("GainSelector").SetCurrentEntry("AnalogAll");
            // Determine the current Gain
            //gain = nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("Gain").Value();
            return ret;
		}
        private byte[] ConvertBitmapToByteArray(Bitmap bitmap)
        {
            using (MemoryStream memoryStream = new MemoryStream())
            {
                bitmap.Save(memoryStream, ImageFormat.Png); // or another format if you prefer
                return memoryStream.ToArray();
            }
        }
		private bool software_trigger(string cameraID)
		{
			try
			{
				peak.core.Device camera = Dict_device[cameraID];
				peak.core.NodeMap nodeMapRemoteDevice = camera.RemoteDevice().NodeMaps()[0];
				nodeMapRemoteDevice.FindNode<peak.core.nodes.CommandNode>("TriggerSoftware").Execute();
				nodeMapRemoteDevice.FindNode<peak.core.nodes.CommandNode>("TriggerSoftware").WaitUntilDone();
                double exposureTime = nodeMapRemoteDevice.FindNode<peak.core.nodes.FloatNode>("ExposureTime").Value();
				Debug.WriteLine("exposureTime = " + exposureTime);
                return true;
			}
			catch (Exception ex)
			{
				Log += string.Format($"Error triggering software: {ex.Message}");
				return false;
			}

		}

		private bool grab(string cameraID, out byte[] image)
		{
			//Debug.WriteLine("Send to debug output.");
			bool ret = false;

            bool res = software_trigger(cameraID);
			peak.core.DataStream dataStream = Dict_DataStreams[cameraID];
			peak.core.Buffer buffer = dataStream.WaitForFinishedBuffer(5000);

            //var iplImg = new peak.ipl.Image((peak.ipl.PixelFormatName)buffer.PixelFormat(), buffer.BasePtr(),
            //    buffer.Size(), buffer.Width(), buffer.Height());
            var iplImg = ids_peak_ipl_extension.BufferToImage(buffer);
            iplImg = imageConverter.Convert(iplImg, targetPixelFormat);

            dataStream.QueueBuffer(buffer);
			
			ImageWidth = Convert.ToInt32(iplImg.Width());
            ImageHeight = Convert.ToInt32(iplImg.Height());
			System.Int32 stride =  Convert.ToInt32(iplImg.PixelFormat().CalculateStorageSizeOfPixels(iplImg.Width()));

            int bytesToCopy = Convert.ToInt32(iplImg.PixelFormat().CalculateStorageSizeOfPixels(iplImg.Width()) * iplImg.Height());
            image = new byte[bytesToCopy];
            Marshal.Copy(iplImg.Data(), image, 0, bytesToCopy);

            ret = true;
			
			return ret;
		}
		public override bool Grab(out bool trimmingHandled)
		{
            trimmingHandled = false;
            string cameraID = GetDevice();
			peak.core.Device camera = Dict_device[cameraID];
			bool ret = camera != null;
			if ( ret && FPS != 0 )
				ret = setFPS(FPS);

			try {
				if ( ret ) {
					int BitWidth = 8;
					Type depth = typeof(byte);
					List<SVisionImage> images = new List<SVisionImage>();
					for ( int i = 0 ; i < NumberOfFrames ; ++i ) {
						byte[] image = null;
						if ( (ret = grab(cameraID, out image)) == true ) {
							if ( image != null ) {
								if (i == NumberOfFrames-1) {
                                    images.Add(new SVisionImage("", image, ImageWidth, 3, BitWidth, 100));
                                }

								
							} else {
								ret = false;
							}
						}
					}
					if ( ret ) {
						SetOutputData(images);
						Log += string.Format("ImageCapture,{0},{1},{2},{3}", this.GetType().Name, ImageWidth, ImageHeight, Channels == 3 ? "24bit Color" : "Monochrome");
					} else {
						LastErrorMessage = new SVisionErrorMessage(this.GetType(), SVisionErrorMessage.ErrorCategories.Others, 17, Properties.Resources.SVisionImageInputPlugIn_ERROR17_1 + DeviceID + Properties.Resources.SVisionImageInputPlugIn_ERROR17_2);
					}
				}
			} catch ( Exception exp ) {
				LastErrorMessage = new SVisionErrorMessage(this.GetType(), SVisionErrorMessage.ErrorCategories.Others, 17, Properties.Resources.SVisionImageInputPlugIn_ERROR17_1 + DeviceID + Properties.Resources.SVisionImageInputPlugIn_ERROR17_2, exp.Message);
				ret = false;
			}

			return ret;
		}
	}
}
