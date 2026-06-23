using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SONY.SVision
{
	/// <summary>
	/// IDSCameraEditor.xaml の相互作用ロジック
	/// </summary>
	public partial class IDSPeakCameraEditor : UserControl, IEndEdit, INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler PropertyChanged;
		protected virtual void OnPropertyChanged(string name)
		{
			if ( PropertyChanged != null ) {
				PropertyChanged(this, new PropertyChangedEventArgs(name));
			}
		}

		IDS_PeakDotNet m_Camera = null;

		public double ExposureTime
		{
			get
			{
				if ( m_Camera == null )
					return 0;

				return m_Camera.ExposureTime;
			}
			set
			{
				if ( m_Camera != null )
					m_Camera.ExposureTime = value;
			}
		}

		public double Gain
		{
			get
			{
				if ( m_Camera == null )
					return 0;

				return m_Camera.Gain;
			}
			set
			{
				if ( m_Camera != null )
					m_Camera.Gain = value;
			}
		}

		public int PixelWidth
		{
			get
			{
				if ( m_Camera == null )
					return 0;

				return m_Camera.ImageWidth;
			}
			set
			{
				if ( m_Camera != null )
					m_Camera.ImageWidth = value;
			}
		}

		public int PixelHeight
		{
			get
			{
				if ( m_Camera == null )
					return 0;

				return m_Camera.ImageHeight;
			}
			set
			{
				if ( m_Camera != null ) 
					m_Camera.ImageHeight = value;
			}
		}


		public int NumberOfFrames
		{
			get
			{
				if ( m_Camera == null )
					return 0;

				return m_Camera.NumberOfFrames;
			}
			set
			{
				if ( m_Camera != null ) 
					m_Camera.NumberOfFrames = value;
			}
		}
		public int FPS
		{
			get
			{
				if ( m_Camera == null )
					return 0;

				return m_Camera.FPS;
			}
			set
			{
				if ( m_Camera != null ) 
					m_Camera.FPS = value;
			}
		}

		public IDSPeakCameraEditor(IDS_PeakDotNet camera)
		{
			m_Camera = camera;

			InitializeComponent();
            
            btnRefreshIDList.ToolTip = Properties.Resources.SVisionImageInputPlugIn_RefreshCameraList;
            string[] cameraIDList = IDS_PeakDotNet.GetIDList();
            if (cameraIDList != null)
			{
				if (cameraIDList.Length > 0)
				{
					int cur = -1;
					for (int i = 0; i < cameraIDList.Length; i++)
					{
                        cmbBxCameraID.Items.Add(i + ": " + cameraIDList[i]);
                        if (m_Camera.DeviceID == cameraIDList[i])
							cur = i;
					}

					if (cur != -1)
					{
						cmbBxCameraID.SelectedIndex = cur;
					}
					else
					{
						cmbBxCameraID.SelectedIndex = 0;
						camera.DeviceID = cameraIDList[0];
					}
				}
				OnPropertyChanged("ExposureTime");
				OnPropertyChanged("Gain");
				OnPropertyChanged("PixelWidth");
				OnPropertyChanged("PixelHeight");
				OnPropertyChanged("Channels");
				OnPropertyChanged("BitsPerPixel");
				OnPropertyChanged("NumberOfFrames");
				OnPropertyChanged("FPS");
				OnPropertyChanged("UseSettingFile");
			}
			
		}
		public bool EndEdit(bool accept)
		{
			return true;
		}

		private void cmbbxUseSettingFile_Checked(object sender, RoutedEventArgs e)
		{
		}
		private void cmbbxUseSettingFile_Unchecked(object sender, RoutedEventArgs e)
		{
		}
		private void cmbBxCameraID_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if ( m_Camera != null ) {
				if ( cmbBxCameraID.SelectedItem != null)
				{
                    string selectedItem = cmbBxCameraID.SelectedItem.ToString();
                    string[] parts = selectedItem.Split(':');
                    if (parts.Length > 1)
                    {
                        string deviceID = parts[1].Trim();
                        m_Camera.DeviceID = deviceID;
                    }
                }
					//m_Camera.DeviceNo = cmbBxCameraID.SelectedIndex;

            }
		}
		private void btnRefreshIDList_Click(object sender, RoutedEventArgs e)
		{

			string[] cameraIDList = IDS_PeakDotNet.GetIDList();

			cmbBxCameraID.Items.Clear();
			if ( cameraIDList.Length > 0 ) {
				int cur = -1;
				for ( int i = 0 ; i < cameraIDList.Length ; i++ ) {
					cmbBxCameraID.Items.Add(cameraIDList[i]);
					if ( m_Camera.DeviceID == cameraIDList[i] )
						cur = i;
				}

				if ( cur != -1 ) {
					cmbBxCameraID.SelectedIndex = cur;
				} else {
					cmbBxCameraID.SelectedIndex = 0;
					m_Camera.DeviceID = cameraIDList[0];
				}
			}
		}

	}
}
