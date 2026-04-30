/* Header file automatically generated from KeyboardListener.idl */
/*
 * File built with Microsoft(R) MIDLRT Compiler Engine Version 10.00.0231 
 */

#pragma warning( disable: 4049 )  /* more than 64k source lines */

/* verify that the <rpcndr.h> version is high enough to compile this file*/
#ifndef __REQUIRED_RPCNDR_H_VERSION__
#define __REQUIRED_RPCNDR_H_VERSION__ 500
#endif

/* verify that the <rpcsal.h> version is high enough to compile this file*/
#ifndef __REQUIRED_RPCSAL_H_VERSION__
#define __REQUIRED_RPCSAL_H_VERSION__ 100
#endif

#include <rpc.h>
#include <rpcndr.h>

#ifndef __RPCNDR_H_VERSION__
#error this stub requires an updated version of <rpcndr.h>
#endif /* __RPCNDR_H_VERSION__ */

#ifndef COM_NO_WINDOWS_H
#include <windows.h>
#include <ole2.h>
#endif /*COM_NO_WINDOWS_H*/
#ifndef __KeyboardListener_h_h__
#define __KeyboardListener_h_h__
#ifndef __KeyboardListener_h_p_h__
#define __KeyboardListener_h_p_h__


#pragma once

// Ensure that the setting of the /ns_prefix command line switch is consistent for all headers.
// If you get an error from the compiler indicating "warning C4005: 'CHECK_NS_PREFIX_STATE': macro redefinition", this
// indicates that you have included two different headers with different settings for the /ns_prefix MIDL command line switch
#if !defined(DISABLE_NS_PREFIX_CHECKS)
#define CHECK_NS_PREFIX_STATE "never"
#endif // !defined(DISABLE_NS_PREFIX_CHECKS)


#pragma push_macro("MIDL_CONST_ID")
#undef MIDL_CONST_ID
#define MIDL_CONST_ID const __declspec(selectany)


// Header files for imported files
#include "winrtbase.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.AI.Actions.ActionsContract\8.0.0.0\Windows.AI.Actions.ActionsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.AI.Agents.AgentsContract\2.0.0.0\Windows.AI.Agents.AgentsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.AI.MachineLearning.MachineLearningContract\5.0.0.0\Windows.AI.MachineLearning.MachineLearningContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.AI.MachineLearning.Preview.MachineLearningPreviewContract\2.0.0.0\Windows.AI.MachineLearning.Preview.MachineLearningPreviewContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Activation.ActivatedEventsContract\1.0.0.0\Windows.ApplicationModel.Activation.ActivatedEventsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Activation.ActivationCameraSettingsContract\1.0.0.0\Windows.ApplicationModel.Activation.ActivationCameraSettingsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Activation.ContactActivatedEventsContract\1.0.0.0\Windows.ApplicationModel.Activation.ContactActivatedEventsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Activation.WebUISearchActivatedEventsContract\1.0.0.0\Windows.ApplicationModel.Activation.WebUISearchActivatedEventsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Background.BackgroundAlarmApplicationContract\1.0.0.0\Windows.ApplicationModel.Background.BackgroundAlarmApplicationContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Calls.Background.CallsBackgroundContract\4.0.0.0\Windows.ApplicationModel.Calls.Background.CallsBackgroundContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Calls.CallsPhoneContract\7.0.0.0\Windows.ApplicationModel.Calls.CallsPhoneContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Calls.CallsVoipContract\5.0.0.0\Windows.ApplicationModel.Calls.CallsVoipContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Calls.LockScreenCallContract\1.0.0.0\Windows.ApplicationModel.Calls.LockScreenCallContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.CommunicationBlocking.CommunicationBlockingContract\2.0.0.0\Windows.ApplicationModel.CommunicationBlocking.CommunicationBlockingContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.FullTrustAppContract\2.0.0.0\Windows.ApplicationModel.FullTrustAppContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Preview.InkWorkspace.PreviewInkWorkspaceContract\1.0.0.0\Windows.ApplicationModel.Preview.InkWorkspace.PreviewInkWorkspaceContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Preview.Notes.PreviewNotesContract\2.0.0.0\Windows.ApplicationModel.Preview.Notes.PreviewNotesContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Preview.StartupAppsPreviewContract\1.0.0.0\Windows.ApplicationModel.Preview.StartupAppsPreviewContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Resources.Management.ResourceIndexerContract\2.0.0.0\Windows.ApplicationModel.Resources.Management.ResourceIndexerContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Search.Core.SearchCoreContract\1.0.0.0\Windows.ApplicationModel.Search.Core.SearchCoreContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Search.SearchContract\1.0.0.0\Windows.ApplicationModel.Search.SearchContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.SocialInfo.SocialInfoContract\2.0.0.0\Windows.ApplicationModel.SocialInfo.SocialInfoContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.StartupTaskContract\3.0.0.0\Windows.ApplicationModel.StartupTaskContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.ApplicationModel.Wallet.WalletContract\2.0.0.0\Windows.ApplicationModel.Wallet.WalletContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.Custom.CustomDeviceContract\1.0.0.0\Windows.Devices.Custom.CustomDeviceContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.DevicesLowLevelContract\3.0.0.0\Windows.Devices.DevicesLowLevelContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.Portable.PortableDeviceContract\1.0.0.0\Windows.Devices.Portable.PortableDeviceContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.Power.PowerGridApiContract\1.0.0.0\Windows.Devices.Power.PowerGridApiContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.Printers.Extensions.ExtensionsContract\2.0.0.0\Windows.Devices.Printers.Extensions.ExtensionsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.Printers.PrintersContract\1.0.0.0\Windows.Devices.Printers.PrintersContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.Scanners.ScannerDeviceContract\1.0.0.0\Windows.Devices.Scanners.ScannerDeviceContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.SmartCards.SmartCardBackgroundTriggerContract\3.0.0.0\Windows.Devices.SmartCards.SmartCardBackgroundTriggerContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.SmartCards.SmartCardEmulatorContract\6.0.0.0\Windows.Devices.SmartCards.SmartCardEmulatorContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Devices.Sms.LegacySmsApiContract\1.0.0.0\Windows.Devices.Sms.LegacySmsApiContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Foundation.FoundationContract\4.0.0.0\Windows.Foundation.FoundationContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Foundation.UniversalApiContract\19.0.0.0\Windows.Foundation.UniversalApiContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Gaming.Input.GamingInputPreviewContract\2.0.0.0\Windows.Gaming.Input.GamingInputPreviewContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Gaming.Preview.GamesEnumerationContract\2.0.0.0\Windows.Gaming.Preview.GamesEnumerationContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Gaming.UI.GameChatOverlayContract\1.0.0.0\Windows.Gaming.UI.GameChatOverlayContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Gaming.UI.GamingUIProviderContract\1.0.0.0\Windows.Gaming.UI.GamingUIProviderContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Gaming.XboxLive.StorageApiContract\1.0.0.0\Windows.Gaming.XboxLive.StorageApiContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Globalization.GlobalizationJapanesePhoneticAnalyzerContract\1.0.0.0\Windows.Globalization.GlobalizationJapanesePhoneticAnalyzerContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Graphics.Printing3D.Printing3DContract\4.0.0.0\Windows.Graphics.Printing3D.Printing3DContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Management.Deployment.Preview.DeploymentPreviewContract\1.0.0.0\Windows.Management.Deployment.Preview.DeploymentPreviewContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Management.Deployment.SharedPackageContainerContract\1.0.0.0\Windows.Management.Deployment.SharedPackageContainerContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Management.Update.WindowsUpdateContract\2.1.0.0\Windows.Management.Update.WindowsUpdateContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Management.Workplace.WorkplaceSettingsContract\1.0.0.0\Windows.Management.Workplace.WorkplaceSettingsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.AppBroadcasting.AppBroadcastingContract\1.0.0.0\Windows.Media.AppBroadcasting.AppBroadcastingContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.AppRecording.AppRecordingContract\1.0.0.0\Windows.Media.AppRecording.AppRecordingContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Capture.AppBroadcastContract\2.0.0.0\Windows.Media.Capture.AppBroadcastContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Capture.AppCaptureContract\4.0.0.0\Windows.Media.Capture.AppCaptureContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Capture.AppCaptureMetadataContract\1.0.0.0\Windows.Media.Capture.AppCaptureMetadataContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Capture.CameraCaptureUIContract\1.0.0.0\Windows.Media.Capture.CameraCaptureUIContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Capture.GameBarContract\1.0.0.0\Windows.Media.Capture.GameBarContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Devices.CallControlContract\1.0.0.0\Windows.Media.Devices.CallControlContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.MediaControlContract\1.0.0.0\Windows.Media.MediaControlContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Playlists.PlaylistsContract\1.0.0.0\Windows.Media.Playlists.PlaylistsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Media.Protection.ProtectionRenewalContract\1.0.0.0\Windows.Media.Protection.ProtectionRenewalContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Networking.Connectivity.WwanContract\3.0.0.0\Windows.Networking.Connectivity.WwanContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Networking.NetworkOperators.LegacyNetworkOperatorsContract\1.0.0.0\Windows.Networking.NetworkOperators.LegacyNetworkOperatorsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Networking.Sockets.ControlChannelTriggerContract\3.0.0.0\Windows.Networking.Sockets.ControlChannelTriggerContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Networking.XboxLive.XboxLiveSecureSocketsContract\1.0.0.0\Windows.Networking.XboxLive.XboxLiveSecureSocketsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Perception.Automation.Core.PerceptionAutomationCoreContract\1.0.0.0\Windows.Perception.Automation.Core.PerceptionAutomationCoreContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Security.EnterpriseData.EnterpriseDataContract\5.0.0.0\Windows.Security.EnterpriseData.EnterpriseDataContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Security.ExchangeActiveSyncProvisioning.EasContract\1.0.0.0\Windows.Security.ExchangeActiveSyncProvisioning.EasContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Security.Isolation.Isolatedwindowsenvironmentcontract\5.0.0.0\Windows.Security.Isolation.Isolatedwindowsenvironmentcontract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Services.Maps.GuidanceContract\3.0.0.0\Windows.Services.Maps.GuidanceContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Services.Maps.LocalSearchContract\4.0.0.0\Windows.Services.Maps.LocalSearchContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Services.Store.StoreContract\4.0.0.0\Windows.Services.Store.StoreContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Services.TargetedContent.TargetedContentContract\1.0.0.0\Windows.Services.TargetedContent.TargetedContentContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Storage.Provider.CloudFilesContract\7.0.0.0\Windows.Storage.Provider.CloudFilesContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.Power.Thermal.PowerThermalApiContract\1.0.0.0\Windows.System.Power.Thermal.PowerThermalApiContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\windows.system.profile.platformautomaticappsignincontract\1.0.0.0\windows.system.profile.platformautomaticappsignincontract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.Profile.ProfileHardwareTokenContract\1.0.0.0\Windows.System.Profile.ProfileHardwareTokenContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.Profile.ProfileRetailInfoContract\1.0.0.0\Windows.System.Profile.ProfileRetailInfoContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.Profile.ProfileSharedModeContract\2.0.0.0\Windows.System.Profile.ProfileSharedModeContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.Profile.SystemManufacturers.SystemManufacturersContract\3.0.0.0\Windows.System.Profile.SystemManufacturers.SystemManufacturersContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.SystemManagementContract\7.0.0.0\Windows.System.SystemManagementContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.UserProfile.UserProfileContract\2.0.0.0\Windows.System.UserProfile.UserProfileContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.System.UserProfile.UserProfileLockScreenContract\1.0.0.0\Windows.System.UserProfile.UserProfileLockScreenContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.ApplicationSettings.ApplicationsSettingsContract\1.0.0.0\Windows.UI.ApplicationSettings.ApplicationsSettingsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Core.AnimationMetrics.AnimationMetricsContract\1.0.0.0\Windows.UI.Core.AnimationMetrics.AnimationMetricsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Core.CoreWindowDialogsContract\1.0.0.0\Windows.UI.Core.CoreWindowDialogsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Input.Preview.Text.PreviewTextContract\1.0.0.0\Windows.UI.Input.Preview.Text.PreviewTextContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Shell.CompanionWindows.CompanionWindowsContract\1.0.0.0\Windows.UI.Shell.CompanionWindows.CompanionWindowsContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Shell.SecurityAppManagerContract\1.0.0.0\Windows.UI.Shell.SecurityAppManagerContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Shell.Tasks.AppTaskContract\2.0.0.0\Windows.UI.Shell.Tasks.AppTaskContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Shell.WindowTabManagerContract\1.0.0.0\Windows.UI.Shell.WindowTabManagerContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.UIAutomation.UIAutomationContract\2.0.0.0\Windows.UI.UIAutomation.UIAutomationContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.ViewManagement.ViewManagementViewScalingContract\1.0.0.0\Windows.UI.ViewManagement.ViewManagementViewScalingContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Xaml.Core.Direct.XamlDirectContract\5.0.0.0\Windows.UI.Xaml.Core.Direct.XamlDirectContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.UI.Xaml.Hosting.HostingContract\5.0.0.0\Windows.UI.Xaml.Hosting.HostingContract.h"
#include "C:\Program Files (x86)\Windows Kits\10\References\10.0.26100.0\Windows.Web.Http.Diagnostics.HttpDiagnosticsContract\2.0.0.0\Windows.Web.Http.Diagnostics.HttpDiagnosticsContract.h"
// Importing Collections header
#include <windows.foundation.collections.h>

#if defined(__cplusplus) && !defined(CINTERFACE)
/* Forward Declarations */
#ifndef ____x_SnipSnap_CKeyboardService_CIKeyboardHook_FWD_DEFINED__
#define ____x_SnipSnap_CKeyboardService_CIKeyboardHook_FWD_DEFINED__

namespace SnipSnap {
    namespace KeyboardService {
        interface IKeyboardHook;
    } /* KeyboardService */
} /* SnipSnap */
#define __x_SnipSnap_CKeyboardService_CIKeyboardHook SnipSnap::KeyboardService::IKeyboardHook

#endif // ____x_SnipSnap_CKeyboardService_CIKeyboardHook_FWD_DEFINED__

// Parameterized interface forward declarations (C++)

// Collection interface definitions

namespace SnipSnap {
    namespace KeyboardService {
        class KeyboardHook;
    } /* KeyboardService */
} /* SnipSnap */




#ifndef DEF___FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_USE
#define DEF___FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("687dd46c-366a-5191-aa91-8af4139764fe"))
ITypedEventHandler<SnipSnap::KeyboardService::KeyboardHook*,IInspectable*> : ITypedEventHandler_impl<Windows::Foundation::Internal::AggregateType<SnipSnap::KeyboardService::KeyboardHook*, SnipSnap::KeyboardService::IKeyboardHook*>,IInspectable*> 
{
    static const wchar_t* z_get_rc_name_impl() 
    {
        return L"Windows.Foundation.TypedEventHandler`2<SnipSnap.KeyboardService.KeyboardHook, Object>"; 
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef ITypedEventHandler<SnipSnap::KeyboardService::KeyboardHook*,IInspectable*> __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_t;
#define __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable Windows::Foundation::__FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_t
/* Foundation */ } /* Windows */ } 

////  Define an alias for the C version of the interface for compatibility purposes.
//#define __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable Windows::Foundation::ITypedEventHandler<SnipSnap::KeyboardService::IKeyboardHook*,IInspectable*>
//#define __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_t Windows::Foundation::ITypedEventHandler<SnipSnap::KeyboardService::IKeyboardHook*,IInspectable*>
#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_USE */







/*
 *
 * Interface SnipSnap.KeyboardService.IKeyboardHook
 *
 * Interface is a part of the implementation of type SnipSnap.KeyboardService.KeyboardHook
 *
 *
 * The IID for this interface was automatically generated by MIDLRT.
 *
 * Interface IID generation seed: SnipSnap.KeyboardService.IKeyboardHook:HRESULT add_HotkeyFired(Windows.Foundation.TypedEventHandler`2<SnipSnap.KeyboardService.KeyboardHook, Object>*,Windows.Foundation.EventRegistrationToken*);HRESULT remove_HotkeyFired(EventRegistrationToken);HRESULT Register();HRESULT Unregister();HRESULT get_InterceptWinShiftS(Boolean*);HRESULT put_InterceptWinShiftS(Boolean);HRESULT get_IsRegistered(Boolean*);
 *
 *
 */
#if !defined(____x_SnipSnap_CKeyboardService_CIKeyboardHook_INTERFACE_DEFINED__)
#define ____x_SnipSnap_CKeyboardService_CIKeyboardHook_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_SnipSnap_KeyboardService_IKeyboardHook[] = L"SnipSnap.KeyboardService.IKeyboardHook";

namespace SnipSnap {
    namespace KeyboardService {
        /* [uuid("18c8bf1a-873a-52d4-b656-4c61c650f1e9"), version, object, exclusiveto] */
        MIDL_INTERFACE("18c8bf1a-873a-52d4-b656-4c61c650f1e9")
        IKeyboardHook : public IInspectable
        {
        public:
            /* [eventadd] */virtual HRESULT STDMETHODCALLTYPE add_HotkeyFired(
                /* [in] */__FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable * handler,
                /* [retval, out] */EventRegistrationToken * token
                ) = 0;
            /* [eventremove] */virtual HRESULT STDMETHODCALLTYPE remove_HotkeyFired(
                /* [in] */EventRegistrationToken token
                ) = 0;
            virtual HRESULT STDMETHODCALLTYPE Register(void) = 0;
            virtual HRESULT STDMETHODCALLTYPE Unregister(void) = 0;
            /* [propget] */virtual HRESULT STDMETHODCALLTYPE get_InterceptWinShiftS(
                /* [out, retval] */::boolean * value
                ) = 0;
            /* [propput] */virtual HRESULT STDMETHODCALLTYPE put_InterceptWinShiftS(
                /* [in] */::boolean value
                ) = 0;
            /* [propget] */virtual HRESULT STDMETHODCALLTYPE get_IsRegistered(
                /* [out, retval] */::boolean * value
                ) = 0;
            
        };

        MIDL_CONST_ID IID & IID_IKeyboardHook=__uuidof(IKeyboardHook);
        
    } /* KeyboardService */
} /* SnipSnap */

EXTERN_C const IID IID___x_SnipSnap_CKeyboardService_CIKeyboardHook;
#endif /* !defined(____x_SnipSnap_CKeyboardService_CIKeyboardHook_INTERFACE_DEFINED__) */


/*
 *
 * Class SnipSnap.KeyboardService.KeyboardHook
 *
 * RuntimeClass can be activated.
 *
 * Class implements the following interfaces:
 *    SnipSnap.KeyboardService.IKeyboardHook ** Default Interface **
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */

#ifndef RUNTIMECLASS_SnipSnap_KeyboardService_KeyboardHook_DEFINED
#define RUNTIMECLASS_SnipSnap_KeyboardService_KeyboardHook_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_SnipSnap_KeyboardService_KeyboardHook[] = L"SnipSnap.KeyboardService.KeyboardHook";
#endif


#else // !defined(__cplusplus)
/* Forward Declarations */
#ifndef ____x_SnipSnap_CKeyboardService_CIKeyboardHook_FWD_DEFINED__
#define ____x_SnipSnap_CKeyboardService_CIKeyboardHook_FWD_DEFINED__
typedef interface __x_SnipSnap_CKeyboardService_CIKeyboardHook __x_SnipSnap_CKeyboardService_CIKeyboardHook;

#endif // ____x_SnipSnap_CKeyboardService_CIKeyboardHook_FWD_DEFINED__

// Parameterized interface forward declarations (C)

// Collection interface definitions


#if !defined(____FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_INTERFACE_DEFINED__)
#define ____FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_INTERFACE_DEFINED__

typedef interface __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable;

typedef struct __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectableVtbl
{
    BEGIN_INTERFACE
    HRESULT ( STDMETHODCALLTYPE *QueryInterface )(__RPC__in __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable * This,
        /* [in] */ __RPC__in REFIID riid,
        /* [annotation][iid_is][out] */ 
        _COM_Outptr_  void **ppvObject);
    ULONG ( STDMETHODCALLTYPE *AddRef )(__RPC__in __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable * This);
    ULONG ( STDMETHODCALLTYPE *Release )(__RPC__in __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable * This);

    HRESULT ( STDMETHODCALLTYPE *Invoke )(__RPC__in __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable * This,/* [in] */ __RPC__in_opt __x_SnipSnap_CKeyboardService_CIKeyboardHook * sender,/* [in] */ __RPC__in_opt IInspectable * e);
    END_INTERFACE
} __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectableVtbl;

interface __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable
{
    CONST_VTBL struct __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectableVtbl *lpVtbl;
};

#ifdef COBJMACROS
#define __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_QueryInterface(This,riid,ppvObject)	\
    ( (This)->lpVtbl -> QueryInterface(This,riid,ppvObject) ) 

#define __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_AddRef(This)	\
    ( (This)->lpVtbl -> AddRef(This) ) 

#define __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_Release(This)	\
    ( (This)->lpVtbl -> Release(This) ) 


#define __FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_Invoke(This,sender,e)	\
    ( (This)->lpVtbl -> Invoke(This,sender,e) ) 
#endif /* COBJMACROS */



#endif // ____FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable_INTERFACE_DEFINED__





/*
 *
 * Interface SnipSnap.KeyboardService.IKeyboardHook
 *
 * Interface is a part of the implementation of type SnipSnap.KeyboardService.KeyboardHook
 *
 *
 * The IID for this interface was automatically generated by MIDLRT.
 *
 * Interface IID generation seed: SnipSnap.KeyboardService.IKeyboardHook:HRESULT add_HotkeyFired(Windows.Foundation.TypedEventHandler`2<SnipSnap.KeyboardService.KeyboardHook, Object>*,Windows.Foundation.EventRegistrationToken*);HRESULT remove_HotkeyFired(EventRegistrationToken);HRESULT Register();HRESULT Unregister();HRESULT get_InterceptWinShiftS(Boolean*);HRESULT put_InterceptWinShiftS(Boolean);HRESULT get_IsRegistered(Boolean*);
 *
 *
 */
#if !defined(____x_SnipSnap_CKeyboardService_CIKeyboardHook_INTERFACE_DEFINED__)
#define ____x_SnipSnap_CKeyboardService_CIKeyboardHook_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_SnipSnap_KeyboardService_IKeyboardHook[] = L"SnipSnap.KeyboardService.IKeyboardHook";
/* [uuid("18c8bf1a-873a-52d4-b656-4c61c650f1e9"), version, object, exclusiveto] */
typedef struct __x_SnipSnap_CKeyboardService_CIKeyboardHookVtbl
{
    BEGIN_INTERFACE
    HRESULT ( STDMETHODCALLTYPE *QueryInterface)(
    __RPC__in __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
    /* [in] */ __RPC__in REFIID riid,
    /* [annotation][iid_is][out] */
    _COM_Outptr_  void **ppvObject
    );

ULONG ( STDMETHODCALLTYPE *AddRef )(
    __RPC__in __x_SnipSnap_CKeyboardService_CIKeyboardHook * This
    );

ULONG ( STDMETHODCALLTYPE *Release )(
    __RPC__in __x_SnipSnap_CKeyboardService_CIKeyboardHook * This
    );

HRESULT ( STDMETHODCALLTYPE *GetIids )(
    __RPC__in __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
    /* [out] */ __RPC__out ULONG *iidCount,
    /* [size_is][size_is][out] */ __RPC__deref_out_ecount_full_opt(*iidCount) IID **iids
    );

HRESULT ( STDMETHODCALLTYPE *GetRuntimeClassName )(
    __RPC__in __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
    /* [out] */ __RPC__deref_out_opt HSTRING *className
    );

HRESULT ( STDMETHODCALLTYPE *GetTrustLevel )(
    __RPC__in __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
    /* [OUT ] */ __RPC__out TrustLevel *trustLevel
    );
/* [eventadd] */HRESULT ( STDMETHODCALLTYPE *add_HotkeyFired )(
        __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
        /* [in] */__FITypedEventHandler_2_SnipSnap__CKeyboardService__CKeyboardHook_IInspectable * handler,
        /* [retval, out] */EventRegistrationToken * token
        );
    /* [eventremove] */HRESULT ( STDMETHODCALLTYPE *remove_HotkeyFired )(
        __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
        /* [in] */EventRegistrationToken token
        );
    HRESULT ( STDMETHODCALLTYPE *Register )(
        __x_SnipSnap_CKeyboardService_CIKeyboardHook * This
        );
    HRESULT ( STDMETHODCALLTYPE *Unregister )(
        __x_SnipSnap_CKeyboardService_CIKeyboardHook * This
        );
    /* [propget] */HRESULT ( STDMETHODCALLTYPE *get_InterceptWinShiftS )(
        __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
        /* [out, retval] */boolean * value
        );
    /* [propput] */HRESULT ( STDMETHODCALLTYPE *put_InterceptWinShiftS )(
        __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
        /* [in] */boolean value
        );
    /* [propget] */HRESULT ( STDMETHODCALLTYPE *get_IsRegistered )(
        __x_SnipSnap_CKeyboardService_CIKeyboardHook * This,
        /* [out, retval] */boolean * value
        );
    END_INTERFACE
    
} __x_SnipSnap_CKeyboardService_CIKeyboardHookVtbl;

interface __x_SnipSnap_CKeyboardService_CIKeyboardHook
{
    CONST_VTBL struct __x_SnipSnap_CKeyboardService_CIKeyboardHookVtbl *lpVtbl;
};

#ifdef COBJMACROS
#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_QueryInterface(This,riid,ppvObject) \
( (This)->lpVtbl->QueryInterface(This,riid,ppvObject) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_AddRef(This) \
        ( (This)->lpVtbl->AddRef(This) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_Release(This) \
        ( (This)->lpVtbl->Release(This) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_GetIids(This,iidCount,iids) \
        ( (This)->lpVtbl->GetIids(This,iidCount,iids) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_GetRuntimeClassName(This,className) \
        ( (This)->lpVtbl->GetRuntimeClassName(This,className) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_GetTrustLevel(This,trustLevel) \
        ( (This)->lpVtbl->GetTrustLevel(This,trustLevel) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_add_HotkeyFired(This,handler,token) \
    ( (This)->lpVtbl->add_HotkeyFired(This,handler,token) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_remove_HotkeyFired(This,token) \
    ( (This)->lpVtbl->remove_HotkeyFired(This,token) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_Register(This) \
    ( (This)->lpVtbl->Register(This) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_Unregister(This) \
    ( (This)->lpVtbl->Unregister(This) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_get_InterceptWinShiftS(This,value) \
    ( (This)->lpVtbl->get_InterceptWinShiftS(This,value) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_put_InterceptWinShiftS(This,value) \
    ( (This)->lpVtbl->put_InterceptWinShiftS(This,value) )

#define __x_SnipSnap_CKeyboardService_CIKeyboardHook_get_IsRegistered(This,value) \
    ( (This)->lpVtbl->get_IsRegistered(This,value) )


#endif /* COBJMACROS */


EXTERN_C const IID IID___x_SnipSnap_CKeyboardService_CIKeyboardHook;
#endif /* !defined(____x_SnipSnap_CKeyboardService_CIKeyboardHook_INTERFACE_DEFINED__) */


/*
 *
 * Class SnipSnap.KeyboardService.KeyboardHook
 *
 * RuntimeClass can be activated.
 *
 * Class implements the following interfaces:
 *    SnipSnap.KeyboardService.IKeyboardHook ** Default Interface **
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */

#ifndef RUNTIMECLASS_SnipSnap_KeyboardService_KeyboardHook_DEFINED
#define RUNTIMECLASS_SnipSnap_KeyboardService_KeyboardHook_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_SnipSnap_KeyboardService_KeyboardHook[] = L"SnipSnap.KeyboardService.KeyboardHook";
#endif


#endif // defined(__cplusplus)
#pragma pop_macro("MIDL_CONST_ID")
#endif // __KeyboardListener_h_p_h__

#endif // __KeyboardListener_h_h__
