package com.taller.torqappointments.ui

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.taller.torqappointments.data.api.*
import com.taller.torqappointments.data.repository.AppRepository
import com.taller.torqappointments.data.repository.Result
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

data class LoginUiState(
    val isLoading: Boolean = false,
    val maskedEmail: String? = null,
    val errorMessage: String? = null,
    val otpSent: Boolean = false
)

data class OtpUiState(
    val isLoading: Boolean = false,
    val errorMessage: String? = null,
    val verified: Boolean = false,
    val customer: CustomerData? = null,
    val vehicles: List<VehicleData> = emptyList()
)

data class AppointmentsUiState(
    val isLoading: Boolean = false,
    val appointments: List<AppointmentData> = emptyList(),
    val errorMessage: String? = null,
    val sessionExpired: Boolean = false
)

data class CreateAppointmentUiState(
    val isLoading: Boolean = false,
    val errorMessage: String? = null,
    val success: Boolean = false,
    val unavailableTimes: List<String> = emptyList()
)

class AppViewModel : ViewModel() {

    val repository = AppRepository()

    private val _loginState = MutableStateFlow(LoginUiState())
    val loginState: StateFlow<LoginUiState> = _loginState.asStateFlow()

    private val _otpState = MutableStateFlow(OtpUiState())
    val otpState: StateFlow<OtpUiState> = _otpState.asStateFlow()

    private val _appointmentsState = MutableStateFlow(AppointmentsUiState())
    val appointmentsState: StateFlow<AppointmentsUiState> = _appointmentsState.asStateFlow()

    private val _createState = MutableStateFlow(CreateAppointmentUiState())
    val createState: StateFlow<CreateAppointmentUiState> = _createState.asStateFlow()

    fun requestOtp(nif: String, email: String) {
        viewModelScope.launch {
            _loginState.value = LoginUiState(isLoading = true)
            when (val result = repository.requestOtp(nif, email)) {
                is Result.Success -> {
                    _loginState.value = LoginUiState(
                        otpSent = true,
                        maskedEmail = result.data.maskedEmail
                    )
                }
                is Result.Error -> {
                    _loginState.value = LoginUiState(errorMessage = result.message)
                }
            }
        }
    }

    fun verifyOtp(otpCode: String) {
        viewModelScope.launch {
            _otpState.value = OtpUiState(isLoading = true)
            when (val result = repository.verifyOtp(otpCode)) {
                is Result.Success -> {
                    _otpState.value = OtpUiState(
                        verified = true,
                        customer = result.data.customer,
                        vehicles = result.data.vehicles
                    )
                }
                is Result.Error -> {
                    _otpState.value = OtpUiState(errorMessage = result.message)
                }
            }
        }
    }

    fun loadAppointments() {
        viewModelScope.launch {
            _appointmentsState.value = AppointmentsUiState(isLoading = true)
            when (val result = repository.getAppointments()) {
                is Result.Success -> {
                    _appointmentsState.value = AppointmentsUiState(appointments = result.data)
                }
                is Result.Error -> {
                    if (result.message.contains("expired", ignoreCase = true)) {
                        _appointmentsState.value = AppointmentsUiState(sessionExpired = true)
                    } else {
                        _appointmentsState.value = AppointmentsUiState(errorMessage = result.message)
                    }
                }
            }
        }
    }

    fun createAppointment(vehicleId: Int, scheduledAt: String, description: String?) {
        viewModelScope.launch {
            _createState.value = _createState.value.copy(isLoading = true, errorMessage = null)
            when (val result = repository.createAppointment(vehicleId, scheduledAt, description)) {
                is Result.Success -> {
                    _createState.value = _createState.value.copy(isLoading = false, success = true)
                }
                is Result.Error -> {
                    _createState.value = _createState.value.copy(isLoading = false, errorMessage = result.message)
                }
            }
        }
    }

    fun loadUnavailableTimes(date: String) {
        viewModelScope.launch {
            _createState.value = _createState.value.copy(isLoading = true, errorMessage = null)
            when (val result = repository.getUnavailableTimes(date)) {
                is Result.Success -> {
                    _createState.value = _createState.value.copy(
                        isLoading = false, 
                        unavailableTimes = result.data
                    )
                }
                is Result.Error -> {
                    _createState.value = _createState.value.copy(
                        isLoading = false, 
                        errorMessage = result.message
                    )
                }
            }
        }
    }

    fun deleteAppointment(appointmentId: Int) {
        viewModelScope.launch {
            when (val result = repository.deleteAppointment(appointmentId)) {
                is Result.Success -> {
                    loadAppointments()
                }
                is Result.Error -> {
                    _appointmentsState.value = _appointmentsState.value.copy(
                        errorMessage = result.message
                    )
                }
            }
        }
    }

    fun resetLoginState() {
        _loginState.value = LoginUiState()
    }

    fun resetOtpState() {
        _otpState.value = OtpUiState()
    }

    fun resetCreateState() {
        _createState.value = CreateAppointmentUiState()
    }

    fun logout() {
        repository.clearSession()
        _loginState.value = LoginUiState()
        _otpState.value = OtpUiState()
        _appointmentsState.value = AppointmentsUiState()
        _createState.value = CreateAppointmentUiState()
    }
}
