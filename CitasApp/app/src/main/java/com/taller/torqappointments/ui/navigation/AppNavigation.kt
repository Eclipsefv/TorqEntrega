package com.taller.torqappointments.ui.navigation

import androidx.compose.animation.*
import androidx.compose.animation.core.tween
import androidx.compose.runtime.*
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import com.taller.torqappointments.ui.AppViewModel
import com.taller.torqappointments.ui.appointments.AppointmentsScreen
import com.taller.torqappointments.ui.create.CreateAppointmentScreen
import com.taller.torqappointments.ui.login.LoginScreen
import com.taller.torqappointments.ui.otp.OtpScreen

object Routes {
    const val LOGIN = "login"
    const val OTP = "otp"
    const val APPOINTMENTS = "appointments"
    const val CREATE_APPOINTMENT = "create_appointment"
}

@Composable
fun AppNavigation(viewModel: AppViewModel) {
    val navController = rememberNavController()

    val loginState by viewModel.loginState.collectAsStateWithLifecycle()
    val otpState by viewModel.otpState.collectAsStateWithLifecycle()
    val appointmentsState by viewModel.appointmentsState.collectAsStateWithLifecycle()
    val createState by viewModel.createState.collectAsStateWithLifecycle()

    LaunchedEffect(loginState.otpSent) {
        if (loginState.otpSent) {
            navController.navigate(Routes.OTP) {
                launchSingleTop = true
            }
        }
    }

    LaunchedEffect(otpState.verified) {
        if (otpState.verified) {
            navController.navigate(Routes.APPOINTMENTS) {
                popUpTo(Routes.LOGIN) { inclusive = true }
            }
        }
    }

    LaunchedEffect(appointmentsState.sessionExpired) {
        if (appointmentsState.sessionExpired) {
            viewModel.logout()
            navController.navigate(Routes.LOGIN) {
                popUpTo(0) { inclusive = true }
            }
        }
    }

    NavHost(
        navController = navController,
        startDestination = Routes.LOGIN,
        enterTransition = {
            slideInHorizontally(
                initialOffsetX = { it },
                animationSpec = tween(300)
            ) + fadeIn(animationSpec = tween(300))
        },
        exitTransition = {
            slideOutHorizontally(
                targetOffsetX = { -it / 3 },
                animationSpec = tween(300)
            ) + fadeOut(animationSpec = tween(300))
        },
        popEnterTransition = {
            slideInHorizontally(
                initialOffsetX = { -it / 3 },
                animationSpec = tween(300)
            ) + fadeIn(animationSpec = tween(300))
        },
        popExitTransition = {
            slideOutHorizontally(
                targetOffsetX = { it },
                animationSpec = tween(300)
            ) + fadeOut(animationSpec = tween(300))
        }
    ) {
        composable(Routes.LOGIN) {
            LoginScreen(
                uiState = loginState,
                onRequestOtp = { nif, email ->
                    viewModel.requestOtp(nif, email)
                }
            )
        }

        composable(Routes.OTP) {
            OtpScreen(
                uiState = otpState,
                maskedEmail = loginState.maskedEmail,
                onVerifyOtp = { code ->
                    viewModel.verifyOtp(code)
                },
                onBack = {
                    viewModel.resetLoginState()
                    viewModel.resetOtpState()
                    navController.popBackStack()
                }
            )
        }

        composable(Routes.APPOINTMENTS) {
            AppointmentsScreen(
                uiState = appointmentsState,
                customer = viewModel.repository.currentCustomer,
                vehicles = viewModel.repository.currentVehicles,
                onCreateAppointment = {
                    viewModel.resetCreateState()
                    navController.navigate(Routes.CREATE_APPOINTMENT)
                },
                onDeleteAppointment = { appointmentId ->
                    viewModel.deleteAppointment(appointmentId)
                },
                onRefresh = { viewModel.loadAppointments() },
                onLogout = {
                    viewModel.logout()
                    navController.navigate(Routes.LOGIN) {
                        popUpTo(0) { inclusive = true }
                    }
                }
            )
        }

        composable(Routes.CREATE_APPOINTMENT) {
            CreateAppointmentScreen(
                uiState = createState,
                vehicles = viewModel.repository.currentVehicles,
                onCreateAppointment = { vehicleId, scheduledAt, description ->
                    viewModel.createAppointment(vehicleId, scheduledAt, description)
                },
                onDateSelected = { date ->
                    viewModel.loadUnavailableTimes(date)
                },
                onBack = { navController.popBackStack() },
                onSuccess = {
                    navController.popBackStack()
                    viewModel.loadAppointments()
                }
            )
        }
    }
}
