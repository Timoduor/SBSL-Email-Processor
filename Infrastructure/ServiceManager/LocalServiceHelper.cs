using System.Collections;
using System.Runtime.InteropServices;

namespace SBSL.EmailFilesProcessor.Infrastructure.ServiceManager
{
    public static class LocalServiceHelper
    {
        //Change service recovery option settings
        private const int ServiceAllAccess = 0xF01FF;
        private const int ScManagerAllAccess = 0xF003F;
        private const int ServiceConfigFailureActions = 0x2;
        private const int ErrorAccessDenied = 5;


        public static void ChangeRevoveryOption(string serviceName,
            ServiceRecoveryOptionHelper.RecoverAction firstFailureAction,
            ServiceRecoveryOptionHelper.RecoverAction secondFailureAction,
            ServiceRecoveryOptionHelper.RecoverAction thirdFailureAction)
        {
            try
            {
                // Open the service control manager
                nint scmHndl = ServiceRecoveryOptionHelper.OpenSCManager(null, null, ScManagerAllAccess);

                long checkValue = default;

                if (Environment.Is64BitProcess)
                    checkValue = scmHndl.ToInt64();
                else
                    checkValue = scmHndl.ToInt32();

                if (checkValue <= 0)
                    return;

                // Open the service
                nint svcHndl = ServiceRecoveryOptionHelper.OpenService(scmHndl, serviceName, ServiceAllAccess);

                long checkValue2 = default;

                if (Environment.Is64BitProcess)
                    checkValue2 = svcHndl.ToInt64();
                else
                    checkValue2 = svcHndl.ToInt32();

                if (checkValue2 <= 0)
                    return;

                ArrayList failureActions = new ArrayList
                {
                    // First Failure Actions and Delay (msec)
                    new FailureAction(firstFailureAction, 0),
                    // Second Failure Actions and Delay (msec)
                    new FailureAction(secondFailureAction, 0),
                    // Subsequent Failures Actions and Delay (msec)
                    new FailureAction(thirdFailureAction, 0)
                };

                int numActions = failureActions.Count;
                int[] myActions = new int[numActions * 2];
                int currInd = 0;

                foreach (FailureAction fa in failureActions)
                {
                    myActions[currInd] = (int)fa.Type;
                    myActions[++currInd] = fa.Delay;
                    currInd++;
                }

                // Need to pack 8 bytes per struct
                nint tmpBuf = Marshal.AllocHGlobal(numActions * 8);

                // Move array into marshallable pointer
                Marshal.Copy(myActions, 0, tmpBuf, numActions * 2);

                // Set the SERVICE_FAILURE_ACTIONS struct
                ServiceRecoveryOptionHelper.ServiceFailureActions config =
                    new ServiceRecoveryOptionHelper.ServiceFailureActions
                    {
                        cActions = 3,
                        dwResetPeriod = 0,
                        lpCommand = null,
                        lpRebootMsg = null,
                        lpsaActions = new nint(Environment.Is64BitProcess ? tmpBuf.ToInt64() : tmpBuf.ToInt32())
                    };

                // Call the ChangeServiceFailureActions() abstraction of ChangeServiceConfig2()
                bool result =
                    ServiceRecoveryOptionHelper.ChangeServiceFailureActions(svcHndl, ServiceConfigFailureActions,
                        ref config);

                //Check the return
                if (!result)
                {
                    int err = ServiceRecoveryOptionHelper.GetLastError();
                    if (err == ErrorAccessDenied) throw new Exception("Access Denied while setting Failure Actions");

                    // Free the memory
                    Marshal.FreeHGlobal(tmpBuf);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Unable to set service recovery options " + ex);
            }
        }
    }
}